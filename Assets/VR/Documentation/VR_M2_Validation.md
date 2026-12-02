# Milestone 2 — VR component interaction

Date: 2026-11-17. Scope: Sy_scene physical component selection. Hardware acceptance remains pending.

## Inspection

- Unity 6000.3.11f1, existing XR_PlayerRig with two XRRayInteractors, independent Trigger/UI Press references and a shared XRInteractionManager.
- Sy_scene was stopped and clean before work. Its model renderers had no colliders.
- Physical PLC is named `PLC`; PageTwo identifies it as `PC3`. This alias is explicit in the adapter.
- M1 previously detected native Oculus Touch devices but Input System pose values remained zero. Device discovery is not proof of working tracking.
- Unity MCP editor tools were unavailable in this session; the connected Editor was accessed through Unity CLI script commands instead.

## Implementation

Flow: existing controller ray -> XRSimpleInteractable -> VRComponentAdapter -> VRComponentSelectionBridge -> shared PageTwo metadata / ComponentSelected event.

- `Assets/VR/Adapters/VRComponentSelectionBridge.cs`: runtime setup after the existing rig is instantiated. Creates exactly five logical targets for PLC, Display/HMI, BLDC motor (Rotor_Alt/Main/Stand grouped), Rotor_Encoder and Switch/aptomat. Reuses existing enabled solid colliders when present; otherwise creates BoxCollider trigger proxies from renderer-local bounds. Proxies follow renderers and are removed with the bridge. No model reparenting or geometry edits.
- `Assets/VR/Adapters/VRComponentAdapter.cs`: event-driven hover/selection, per-interactor hover set, persistent single selected component, duplicate selection suppression, multi-renderer/material-slot feedback using MaterialPropertyBlock. Blue hover, green selected, original blocks restored on exit/selection change/disable. Materials without `_BaseColor` are left untouched.
- `Assets/VR/Adapters/VRControllerTrackingGuard.cs`: hides ray/visual when tracking is invalid. Prefers existing Input System pose driver. When native XR provides valid position+rotation but the action tracking state is unavailable, drives the existing controller transform from the native pose and feeds native trigger into XRI's supported manual button reader. Native fallback stays latched for the current session to avoid transient action states resetting controller pose to zero. This fallback still needs hardware testing.
- `Assets/VR/Scripts/XRM1Session.cs`: adds the bridge to the existing runtime rig. No replacement origin or manager.
- `Assets/Scripts/PageTwoPartsController.cs`: exposes read-only metadata accessors and a guarded SelectComponent entry point. Existing desktop button workflow and RenderTexture preview remain in place. No duplicate description database.

Both rays retain their existing physics masks, use Default interaction layer, straight 10 m rays and the rig manager; trigger colliders are included. Socket colliders may still occlude targets physically, but sockets have no component adapter and are not selected by M2. No grab, UI click, locomotion or PLC command is added.

Only the five named equipment groups are supported. Board, frame, table, wires, sockets and decorative geometry are intentionally excluded. Temporary runtime target names start with `VRComponent_`; added collider objects are named `VRSelectionCollider`.

## Information UI boundary

Sy_scene has no compatible component-information panel. The bridge exposes Selected plus ComponentSelected(index, label, description), using PageTwo metadata. Selecting a physical component logs its stable metadata identifier. It does not open a newly invented panel or invoke the StartScene preview camera from Sy_scene. StartScene XR remains deferred. M3 should subscribe to this event and present the existing metadata in a suitable World Space panel.

## Validation

| Check | Result | Evidence / limit |
|---|---|---|
| Compilation | PASS | Unity recompile completed, failed=false, errors=[] |
| Five logical selection targets | PASS | Play test found exactly five adapters |
| Dual-controller hover bookkeeping | PASS | Synthetic left/right hover events; removing one retained highlight |
| Hover exit restoration | PASS | MaterialPropertyBlock color restored after both exits |
| Duplicate selection suppression | PASS | Two select events on the same target produced one bridge event |
| Selection change and previous appearance | PASS | Second component selected, prior block restored |
| Shared component metadata | PASS | Existing PageTwo identity/label/description used |
| Actual ray hit and Trigger on Quest | NOT TESTED | No hardware acceptance performed in this turn |
| Native tracking fallback on Quest | NOT TESTED | Implementation compiled; pose/trigger continuity requires headset testing |
| Complete desktop lesson regression | NOT TESTED | Existing business logic not changed; full exercise was not replayed |
| Sy_scene information panel | NOT TESTED | Integration deferred to M3; event/data boundary implemented |
| Console completely clean | FAIL | Runtime NullReferenceException in PointRuntimePanel.SetOverview line 488, called from Bai1PointController.RefreshPanel/Update; not modified as part of M2 |
| Scene preservation | PASS | No scene save/rebuild issued; Play test stopped afterward |

Test harness: `Temp/TestM2.cs` (temporary), synthetic XRI events in actual Editor Play Mode. It does not prove physical controller rays, optics or user comfort. Editor auto-tick was returned to disabled after tests.

## Manual acceptance / M3 readiness

1. Enable VR through the existing M1 menu, enter Air Link and run Sy_scene.
2. Move each controller; confirm its model/ray follows and disappears when tracking is lost. Inspect `[XR M2]` source diagnostics.
3. Aim each ray at each of the five equipment targets; verify blue hover, green selection and one selection log per changed component.
4. Hover one target with both hands, then withdraw one hand; highlight must remain.
5. Change selection and release trigger; selected state should persist. Confirm no socket/wiring operation or motor command occurs.
6. Exit VR and check desktop component preview, wiring and HMI through their existing controls.

The event/data adapter is ready for M3 integration work. Hardware interaction and the unrelated scoring-panel exception remain open; M2 is not fully accepted until these validation gaps are resolved.
