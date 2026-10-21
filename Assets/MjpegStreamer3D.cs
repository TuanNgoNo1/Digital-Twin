using UnityEngine;
using System.Collections;
using UnityEngine.Networking;

public class MjpegStreamer3D : MonoBehaviour
{
    private const float MinimumUpdateInterval = 0.2f;
    private const string DefaultStreamUrl =
        "http://103.238.69.131:8080/cam1/snapshot.jpg";

    [Header("Cấu hình kết nối camera")]
    public string streamUrl = DefaultStreamUrl;

    [Header("Tốc độ làm mới (giây)")]
    public float updateInterval = 0.2f;

    [Header("Khôi phục khi camera chậm")]
    [Min(2)] public int requestTimeoutSeconds = 4;
    [Min(0.2f)] public float retryDelay = 0.5f;

    private Renderer screenRenderer;
    private Material screenMaterial;
    private Texture2D currentTexture;

    void Start()
    {
        if (
            string.IsNullOrWhiteSpace(streamUrl)
            || streamUrl.IndexOf(
                "unacquiescent-quiana-excepable.ngrok-free.dev",
                System.StringComparison.OrdinalIgnoreCase
            ) >= 0
        )
        {
            streamUrl = DefaultStreamUrl;
        }

        // Tự động lấy Renderer của vật thể (Plane/Quad/Cube)
        screenRenderer = GetComponent<Renderer>();

        if (screenRenderer == null)
        {
            Debug.LogError("Lỗi: Script này phải được gán vào một vật thể 3D có Mesh Renderer!");
            return;
        }

        screenMaterial = screenRenderer.material;
        StartCoroutine(GetStream());
    }

    IEnumerator GetStream()
    {
        // Hỗ trợ cả URL cũ action=stream và URL snapshot trực tiếp.
        string snapshotUrl = streamUrl.Replace("action=stream", "action=snapshot");

        while (true)
        {
            string separator = snapshotUrl.Contains("?") ? "&" : "?";
            string requestUrl =
                snapshotUrl
                + separator
                + "t="
                + System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            using (UnityWebRequest uwr = UnityWebRequestTexture.GetTexture(requestUrl))
            {
                uwr.SetRequestHeader("ngrok-skip-browser-warning", "true");
                // Không để một snapshot lỗi giữ coroutine vô thời hạn.
                uwr.timeout = Mathf.Max(2, requestTimeoutSeconds);
                yield return uwr.SendWebRequest();

                if (uwr.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogWarning("<color=orange>Cam retry:</color> " + uwr.error);
                    yield return new WaitForSecondsRealtime(Mathf.Max(0.2f, retryDelay));
                    continue;
                }
                else
                {
                    Texture2D newTexture = DownloadHandlerTexture.GetContent(uwr);
                    if (newTexture != null)
                    {
                        Texture2D oldTexture = currentTexture;
                        currentTexture = newTexture;
                        screenMaterial.mainTexture = currentTexture;

                        if (oldTexture != null && oldTexture != currentTexture)
                        {
                            Destroy(oldTexture);
                        }
                    }
                }
            }

            // Camera nguồn khoảng 5 FPS; gọi nhanh hơn chỉ làm dồn request và gây đơ.
            yield return new WaitForSecondsRealtime(
                Mathf.Max(MinimumUpdateInterval, updateInterval)
            );
        }
    }

    void OnDestroy()
    {
        if (currentTexture != null) Destroy(currentTexture);
        if (screenMaterial != null) Destroy(screenMaterial);
    }
}
