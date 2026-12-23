#!/usr/bin/env python3
"""HTTP gateway compatible with PiGatewayHsl, backed by the MIT fxplc driver."""

import asyncio
import json
import os
import threading
import time
from datetime import datetime, timezone
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from typing import Any, Coroutine

from fxplc.client.FXPLCClient import FXPLCClient
from fxplc.client.number_type import NumberType
from fxplc.transports.TransportSerial import TransportSerial


SERIAL_PORT = os.getenv(
    "FXPLC_SERIAL_PORT", "/dev/serial/by-id/usb-1a86_USB_Serial-if00-port0"
)
HTTP_HOST = os.getenv("FXPLC_HTTP_HOST", "127.0.0.1")
HTTP_PORT = int(os.getenv("FXPLC_HTTP_PORT", "5001"))
ALLOW_WRITES = os.getenv("FXPLC_ALLOW_WRITES", "0") == "1"
PULSE_SECONDS = float(os.getenv("FXPLC_PULSE_SECONDS", "0.1"))
ENCODER_PULSES_PER_REV = float(os.getenv("FXPLC_ENCODER_PULSES_PER_REV", "5000"))
SPEED_SAMPLE_SECONDS = float(os.getenv("FXPLC_SPEED_SAMPLE_SECONDS", "0.1"))
MAX_PULSE_FREQUENCY = int(os.getenv("FXPLC_MAX_PULSE_FREQUENCY", "100000"))

BIT_START = "M1"
BIT_FWD = "M2"
BIT_RUN_ROT = "M4"
BIT_RUN_ANGLE = "M5"
BIT_REV = "M8"
BIT_RESET_COUNTER = "M12"
BIT_RESET_ALL = "M13"
BIT_ERR_RESET = "M14"
BIT_SPEED_UP = "M15"
BIT_SPEED_DOWN = "M16"
BIT_STOP = "M17"

REG_PLSY_FREQUENCY = "D100"
REG_TARGET_PULSES = "D104"
REG_PLSY_PULSES = "D110"
REG_TARGET_ROTATIONS = "D112"
REG_TARGET_ANGLE = "D114"
REG_PULSE_FREQUENCY_LEGACY = "D128"
REG_SPEED_SET = "D146"
REG_ENCODER_COUNT = "D120"
REG_FEEDBACK_ROTATIONS = "D124"
REG_SPEED_SAMPLE_LEGACY = "D164"
REG_SPEED_SAMPLE = "D210"
REG_SPEED_SAMPLE_SIGNED = "D220"
REG_FEEDBACK_ANGLE = "D230"


def utc_now() -> str:
    return datetime.now(timezone.utc).isoformat()


class PlcRuntime:
    def __init__(self) -> None:
        self.loop = asyncio.new_event_loop()
        self.thread = threading.Thread(target=self._run_loop, daemon=True)
        self.ready = threading.Event()
        self.client: FXPLCClient | None = None
        self.move_end_monotonic: float | None = None
        self.state: dict[str, Any] = {
            "runId": "",
            "lessonId": "TH1",
            "userId": "demo-user",
            "timestamp": utc_now(),
            "action": "",
            "running": False,
            "speedRpm": 0,
            "setSpeedRpm": 0,
            "pulseFrequency": 0,
            "count": 0,
            "rotations": 0,
            "angle": 0,
            "encoderCount": 0,
            "rotationsExact": 0,
            "pulsesPerSample": 0,
            "speedRawD164": 0,
            "motionMode": "",
            "direction": "forward",
            "backendSynced": False,
            "backendStatus": "STARTING",
        }

    def _run_loop(self) -> None:
        asyncio.set_event_loop(self.loop)
        self.loop.run_until_complete(self._connect())
        self.ready.set()
        self.loop.run_forever()

    async def _connect(self) -> None:
        transport = TransportSerial(SERIAL_PORT, baudrate=9600, timeout=1)
        self.client = FXPLCClient(transport)

    def start(self) -> None:
        self.thread.start()
        if not self.ready.wait(timeout=5):
            raise RuntimeError("PLC runtime did not initialize")

    def run(self, operation: Coroutine[Any, Any, Any], timeout: float = 15) -> Any:
        future = asyncio.run_coroutine_threadsafe(operation, self.loop)
        return future.result(timeout=timeout)

    def require_client(self) -> FXPLCClient:
        if self.client is None:
            raise RuntimeError("PLC client is not connected")
        return self.client

    def require_writes(self) -> None:
        if not ALLOW_WRITES:
            raise PermissionError("fxplc gateway is in read-only mode")

    async def read_int(self, register: str) -> int:
        return await self.require_client().read_int(register)

    async def read_dint(self, register: str) -> int:
        return int(
            await self.require_client().read_number(register, NumberType.DoubleWordSigned)
        )

    async def read_bit(self, register: str) -> bool:
        return await self.require_client().read_bit(register)

    async def write_int(self, register: str, value: int) -> None:
        self.require_writes()
        await self.require_client().write_int(register, value)

    async def write_dint(self, register: str, value: int) -> None:
        self.require_writes()
        await self.require_client().write_number(
            register, value, NumberType.DoubleWordSigned
        )

    async def write_bit(self, register: str, value: bool) -> None:
        self.require_writes()
        await self.require_client().write_bit(register, value)

    async def pulse(self, register: str) -> None:
        await self.write_bit(register, True)
        await asyncio.sleep(PULSE_SECONDS)
        await self.write_bit(register, False)

    async def pulse_direction(self, direction: str) -> None:
        forward = direction.lower() != "reverse"
        self.state["direction"] = "forward" if forward else "reverse"
        await self.pulse(BIT_FWD if forward else BIT_REV)

    async def telemetry(self) -> dict[str, Any]:
        errors: list[str] = []

        encoder_count = 0
        speed_sample = 0
        try:
            encoder_count = await self.read_dint(REG_ENCODER_COUNT)
            self.state["count"] = encoder_count
            self.state["encoderCount"] = encoder_count
            self.state["rotationsExact"] = encoder_count / ENCODER_PULSES_PER_REV
        except Exception as exc:
            errors.append(f"{REG_ENCODER_COUNT}: {exc}")

        try:
            self.state["rotations"] = await self.read_dint(REG_FEEDBACK_ROTATIONS)
        except Exception as exc:
            errors.append(f"{REG_FEEDBACK_ROTATIONS}: {exc}")
            self.state["rotations"] = int(encoder_count / ENCODER_PULSES_PER_REV)

        try:
            self.state["angle"] = await self.read_dint(REG_FEEDBACK_ANGLE)
        except Exception as exc:
            errors.append(f"{REG_FEEDBACK_ANGLE}: {exc}")
            self.state["angle"] = int(encoder_count * 360 / ENCODER_PULSES_PER_REV)

        try:
            self.state["setSpeedRpm"] = await self.read_int(REG_SPEED_SET)
        except Exception as exc:
            errors.append(f"{REG_SPEED_SET}: {exc}")

        try:
            self.state["pulseFrequency"] = await self.read_dint(REG_PLSY_FREQUENCY)
        except Exception as exc:
            errors.append(f"{REG_PLSY_FREQUENCY}: {exc}")

        try:
            speed_sample = await self.read_dint(REG_SPEED_SAMPLE)
        except Exception as exc:
            errors.append(f"{REG_SPEED_SAMPLE}: {exc}")

        try:
            signed_speed_sample = await self.read_dint(REG_SPEED_SAMPLE_SIGNED)
            if speed_sample == 0 and signed_speed_sample != 0:
                speed_sample = signed_speed_sample
        except Exception as exc:
            errors.append(f"{REG_SPEED_SAMPLE_SIGNED}: {exc}")

        try:
            d164_sample = await self.read_int(REG_SPEED_SAMPLE_LEGACY)
            self.state["speedRawD164"] = d164_sample
            if speed_sample == 0 and d164_sample != 0:
                speed_sample = d164_sample
        except Exception as exc:
            errors.append(f"{REG_SPEED_SAMPLE_LEGACY}: {exc}")

        self.state["pulsesPerSample"] = speed_sample
        measured_speed_rpm = round(
            abs(speed_sample) * 60 / ENCODER_PULSES_PER_REV / SPEED_SAMPLE_SECONDS,
            2,
        )

        move_finished_by_timer = False
        if (
            self.state["running"]
            and self.move_end_monotonic is not None
            and time.monotonic() >= self.move_end_monotonic
        ):
            self.state["running"] = False
            self.move_end_monotonic = None
            move_finished_by_timer = True

        if measured_speed_rpm > 0.5 and not move_finished_by_timer:
            self.state["running"] = True

        set_speed_rpm = float(self.state.get("setSpeedRpm") or 0)
        if (
            self.state["running"]
            and set_speed_rpm > 0
            and measured_speed_rpm < set_speed_rpm * 0.5
        ):
            self.state["speedRpm"] = round(set_speed_rpm, 2)
        elif move_finished_by_timer:
            self.state["speedRpm"] = 0
        else:
            self.state["speedRpm"] = measured_speed_rpm

        self.state["timestamp"] = utc_now()
        self.state["backendSynced"] = not errors
        self.state["backendStatus"] = "SYNCED" if not errors else "; ".join(errors)
        return self.state

    async def debug(self) -> dict[str, Any]:
        result: dict[str, Any] = {}
        int_registers = {
            "D104_targetPulses": "D104",
            "D112_rotationsSet": "D112",
            "D114_angleSet": "D114",
            "D128_pulseFrequencyLegacy": REG_PULSE_FREQUENCY_LEGACY,
            "D146_speedSetRpm": "D146",
            "D164_encPer100ms": "D164",
        }
        dword_registers = {
            "D100_plsyFrequency": REG_PLSY_FREQUENCY,
            "D110_plsyPulses": REG_PLSY_PULSES,
            "D120_encoderCount": "D120",
            "D124_rotationsFeedback": "D124",
            "D210_speedSample": "D210",
            "D220_speedSampleSigned": "D220",
            "D230_angleFeedback": "D230",
        }
        bit_registers = {
            "M1_run": "M1",
            "M2_fwd": "M2",
            "M4_runRotMode": "M4",
            "M5_runAngleMode": "M5",
            "M8_rev": "M8",
            "M12_rstCnt": "M12",
            "M13_rstAll": "M13",
            "M14_errRst": "M14",
            "M17_stop": "M17",
            "M8029_done": "M8029",
        }
        for key, register in int_registers.items():
            result[key] = await self._debug_value(self.read_int(register))
        for key, register in dword_registers.items():
            result[key] = await self._debug_value(self.read_dint(register))
        for key, register in bit_registers.items():
            result[key] = await self._debug_value(self.read_bit(register))
        return result

    async def _debug_value(self, operation: Coroutine[Any, Any, Any]) -> dict[str, Any]:
        try:
            return {"ok": True, "val": await operation, "msg": "Success"}
        except Exception as exc:
            return {"ok": False, "val": None, "msg": str(exc)}

    async def control(self, command: dict[str, Any]) -> dict[str, Any]:
        self.require_writes()
        action = str(command.get("action", "")).upper()
        self.state["action"] = command.get("action", "")
        self.state["timestamp"] = utc_now()
        for key in ("runId", "lessonId", "userId"):
            if command.get(key):
                self.state[key] = command[key]

        if action == "ON":
            requested_speed = float(command.get("speed", 0))
            if requested_speed <= 0:
                raise ValueError("speed must be greater than 0 RPM")
            speed_value = max(1, min(100, int(requested_speed)))
            rotations = float(command.get("rotations", 0))
            angle = float(command.get("angle", 0))
            mode = str(command.get("mode", self.state.get("motionMode", ""))).lower()
            if mode == "rotations" or (not mode and rotations > 0):
                if rotations <= 0:
                    raise ValueError("rotations must be greater than 0")
                self.state["motionMode"] = "rotations"
                pulse_count = int(round(rotations * ENCODER_PULSES_PER_REV))
            elif mode == "angle" or (not mode and angle > 0):
                if angle <= 0:
                    raise ValueError("angle must be greater than 0")
                self.state["motionMode"] = "angle"
                pulse_count = int(round(angle * ENCODER_PULSES_PER_REV / 360))
            else:
                raise ValueError("mode must be rotations or angle with a positive target")

            pulse_frequency = int(
                round(speed_value * ENCODER_PULSES_PER_REV / 60)
            )
            if pulse_frequency <= 0 or pulse_frequency > MAX_PULSE_FREQUENCY:
                raise ValueError(
                    f"calculated pulse frequency {pulse_frequency} is outside "
                    f"1..{MAX_PULSE_FREQUENCY} Hz"
                )
            if pulse_count <= 0 or pulse_count > 2_147_483_647:
                raise ValueError("calculated pulse count is outside DPLSY range")

            await self.pulse_direction(str(command.get("direction", "forward")))
            self.state["setSpeedRpm"] = speed_value
            await self.write_int(REG_SPEED_SET, speed_value)
            await self.write_dint(REG_PLSY_FREQUENCY, pulse_frequency)
            await self.write_dint(REG_PLSY_PULSES, pulse_count)

            if self.state["motionMode"] == "rotations":
                await self.write_int(REG_TARGET_ROTATIONS, int(rotations))
                await self.write_int(REG_TARGET_ANGLE, 0)
                await self.write_bit(BIT_RUN_ANGLE, False)
                await self.pulse(BIT_RUN_ROT)
            else:
                await self.write_int(REG_TARGET_ANGLE, int(angle))
                await self.write_int(REG_TARGET_ROTATIONS, 0)
                await self.write_bit(BIT_RUN_ROT, False)
                await self.pulse(BIT_RUN_ANGLE)
            await self.pulse(BIT_START)
            self.state["running"] = True
            self.move_end_monotonic = (
                time.monotonic() + pulse_count / pulse_frequency + 0.5
            )
        elif action == "OFF":
            await self.write_bit(BIT_START, False)
            await self.pulse(BIT_STOP)
            self.state["running"] = False
            self.move_end_monotonic = None
        elif action in ("SPEED_UP", "SPEED_DOWN"):
            count = max(1, int(float(command.get("speed", 1))))
            register = BIT_SPEED_UP if action == "SPEED_UP" else BIT_SPEED_DOWN
            for _ in range(count):
                await self.pulse(register)
        elif action == "SET_SPEED":
            value = max(1, min(100, int(float(command.get("speed", 1)))))
            self.state["setSpeedRpm"] = value
            await self.write_int(REG_SPEED_SET, value)
            pulse_frequency = int(round(value * ENCODER_PULSES_PER_REV / 60))
            await self.write_dint(REG_PLSY_FREQUENCY, pulse_frequency)
        elif action == "SET_ROTATIONS":
            value = float(command.get("rotations", 0))
            if value <= 0:
                raise ValueError("rotations must be greater than 0")
            self.state["motionMode"] = "rotations"
            await self.write_int(REG_TARGET_ROTATIONS, int(value))
            await self.write_int(REG_TARGET_ANGLE, 0)
            await self.write_dint(
                REG_PLSY_PULSES, int(round(value * ENCODER_PULSES_PER_REV))
            )
            await self.write_bit(BIT_RUN_ANGLE, False)
            await self.pulse(BIT_RUN_ROT)
        elif action == "SET_ANGLE":
            value = float(command.get("angle", 0))
            if value <= 0:
                raise ValueError("angle must be greater than 0")
            self.state["motionMode"] = "angle"
            await self.write_int(REG_TARGET_ANGLE, int(value))
            await self.write_int(REG_TARGET_ROTATIONS, 0)
            await self.write_dint(
                REG_PLSY_PULSES,
                int(round(value * ENCODER_PULSES_PER_REV / 360)),
            )
            await self.write_bit(BIT_RUN_ROT, False)
            await self.pulse(BIT_RUN_ANGLE)
        elif action == "SET_DIRECTION":
            await self.pulse_direction(str(command.get("direction", "forward")))
        elif action == "RESET_COUNTER":
            await self.pulse(BIT_RESET_COUNTER)
        elif action == "RESET":
            await self.pulse(BIT_RESET_ALL)
        elif action == "ERR_RESET":
            await self.pulse(BIT_RESET_ALL)
            await self.write_int(REG_TARGET_ROTATIONS, 0)
            await self.write_int(REG_TARGET_ANGLE, 0)
            await self.write_int(REG_SPEED_SET, 0)
            await self.write_dint(REG_PLSY_FREQUENCY, 0)
            await self.write_dint(REG_PLSY_PULSES, 0)
            await self.write_bit(BIT_RUN_ROT, False)
            await self.write_bit(BIT_RUN_ANGLE, False)
            self.state["motionMode"] = ""
            self.state["setSpeedRpm"] = 0
        else:
            raise ValueError(f"Unsupported action: {action}")
        return self.state


runtime = PlcRuntime()


class GatewayHandler(BaseHTTPRequestHandler):
    server_version = "FxPlcGateway/1.0"

    def do_OPTIONS(self) -> None:
        self.respond(204, None)

    def do_GET(self) -> None:
        path = self.path.rstrip("/")
        try:
            if path == "/health":
                self.respond(
                    200,
                    {
                        "gateway": "fxplc",
                        "allowWrites": ALLOW_WRITES,
                        "serialPort": SERIAL_PORT,
                    },
                )
            elif path == "/telemetry":
                self.respond(200, runtime.run(runtime.telemetry()))
            elif path == "/debug":
                self.respond(200, runtime.run(runtime.debug(), timeout=30))
            else:
                self.respond(404, {"error": "not found"})
        except Exception as exc:
            self.respond(503, {"error": str(exc), "gateway": "fxplc"})

    def do_POST(self) -> None:
        path = self.path.rstrip("/")
        try:
            length = int(self.headers.get("Content-Length", "0"))
            body = json.loads(self.rfile.read(length) or b"{}")
            if path == "/control":
                self.respond(200, runtime.run(runtime.control(body), timeout=60))
            else:
                self.respond(404, {"error": "not found"})
        except PermissionError as exc:
            self.respond(423, {"error": str(exc), "gateway": "fxplc"})
        except Exception as exc:
            self.respond(503, {"error": str(exc), "gateway": "fxplc"})

    def log_message(self, format_string: str, *args: Any) -> None:
        print(f"{self.address_string()} - {format_string % args}", flush=True)

    def respond(self, status: int, payload: Any) -> None:
        body = b"" if payload is None else json.dumps(payload).encode("utf-8")
        self.send_response(status)
        self.send_header("Access-Control-Allow-Origin", "*")
        self.send_header("Access-Control-Allow-Methods", "GET, POST, OPTIONS")
        self.send_header("Access-Control-Allow-Headers", "Content-Type")
        self.send_header("Content-Type", "application/json")
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        if body:
            self.wfile.write(body)


def main() -> None:
    runtime.start()
    print(
        f"fxplc gateway on http://{HTTP_HOST}:{HTTP_PORT}; "
        f"serial={SERIAL_PORT}; allow_writes={ALLOW_WRITES}",
        flush=True,
    )
    ThreadingHTTPServer((HTTP_HOST, HTTP_PORT), GatewayHandler).serve_forever()


if __name__ == "__main__":
    main()
