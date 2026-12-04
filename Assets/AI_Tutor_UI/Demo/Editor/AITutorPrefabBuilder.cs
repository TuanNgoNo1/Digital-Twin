using System;
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace PDTwin.AITutor
{
    public static class AITutorPrefabBuilder
    {
        public const string Root = "Assets/AI_Tutor_UI";
        private static readonly Color Navy = new Color32(23, 61, 107, 255);
        private static readonly Color Blue = new Color32(20, 97, 216, 255);
        private static readonly Color Ink = new Color32(24, 37, 54, 255);
        private static readonly Color Gray = new Color32(82, 99, 119, 255);
        private static readonly Color Border = new Color32(214, 225, 236, 255);
        private static Font font;
        private static Sprite rounded, robot, mic, person, book;

        public static GameObject Build()
        {
            if (EditorApplication.isPlaying || SceneManager.GetActiveScene().path != "Assets/Scenes/Sy_scene.unity")
                throw new InvalidOperationException("Mở Sy_scene ở Edit Mode trước khi dựng panel.");
            if (SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("Sy_scene đang có thay đổi chưa lưu.");
            foreach (string directory in new[] { "Prefabs", "Fonts", "Sprites", "Materials" })
                Directory.CreateDirectory(Root + "/" + directory);
            AssetDatabase.Refresh();
            CopyFont("LiberationSans.ttf");
            CopyFont("LiberationSans - OFL.txt");
            font = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Fonts/LiberationSans.ttf");
            rounded = Raster("Rounded", (x, y) => Mathf.Max(0, 1f - (new Vector2(Mathf.Max(Mathf.Abs(x) - 18, 0), Mathf.Max(Mathf.Abs(y) - 18, 0)).magnitude - 12f + .5f)), true);
            robot = Raster("Robot", Robot);
            mic = Raster("Microphone", Microphone);
            person = Raster("Person", Person);
            book = Raster("Book", Book);

            var user = BuildMessage(false);
            var assistant = BuildMessage(true);
            var content = BuildPanel(user, assistant);
            BuildVR(content);
            var sceneInstance = AttachDemo(content);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(sceneInstance.scene);
            if (!EditorSceneManager.SaveScene(sceneInstance.scene))
                throw new IOException("Không lưu được scene hiện tại.");
            Selection.activeGameObject = sceneInstance;
            return sceneInstance;
        }

        public static void Export(string output)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            AssetDatabase.ExportPackage(new[] { Root + "/Prefabs", Root + "/Scripts", Root + "/Fonts",
                Root + "/Sprites", Root + "/README.md" }, output, ExportPackageOptions.Recurse);
        }

        private static GameObject AttachDemo(GameObject content)
        {
            var scene = SceneManager.GetActiveScene();
            var roots = scene.GetRootGameObjects();
            var host = Array.Find(roots, root => root.name == "HMI_Runtime_Canvas" && root.GetComponent<Canvas>());
            if (!host) throw new InvalidOperationException("Thiếu HMI_Runtime_Canvas trong Sy_scene.");
            var existing = Array.Find(roots, root => root.name == "AI Tutor Demo");
            if (existing) throw new InvalidOperationException("Scene đã có AI Tutor Demo.");
            var circuit = UnityEngine.Object.FindFirstObjectByType<CircuitManager>();
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(content, host.transform);
            Undo.RegisterCreatedObjectUndo(instance, "Add AI Tutor panel");
            Stretch((RectTransform)instance.transform, new Vector2(.671f, .062f), new Vector2(.975f, .779f));
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
            var demo = new GameObject("AI Tutor Demo");
            Undo.RegisterCreatedObjectUndo(demo, "Add AI Tutor demo");
            Bind(demo.AddComponent<AITutorMockController>(), ("panel", instance.GetComponent<AITutorPanelView>()), ("circuit", circuit));
            return instance;
        }

        private static void BuildVR(GameObject content)
        {
            var root = Node("AI_Tutor_VR", null);
            root.sizeDelta = new Vector2(650, 850);
            root.localScale = Vector3.one * .001f;
            var canvas = root.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            root.gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();
            var nested = (GameObject)PrefabUtility.InstantiatePrefab(content, root);
            Stretch((RectTransform)nested.transform, Vector2.zero, Vector2.one);
            var view = nested.GetComponent<AITutorPanelView>();
            var so = new SerializedObject(view);
            so.FindProperty("interactionMode").enumValueIndex = (int)AITutorInteractionMode.VR;
            so.ApplyModifiedPropertiesWithoutUndo();
            var title = nested.transform.Find("Body/Microphone/Title").GetComponent<Text>();
            var hint = nested.transform.Find("Body/Microphone/Hint").GetComponent<Text>();
            var control = nested.transform.Find("Body/InteractionHint").GetComponent<Text>();
            title.text = "GIỮ TRIGGER ĐỂ NÓI";
            hint.text = "Thả Trigger để gửi câu hỏi";
            control.text = "Hướng tia laser vào nút microphone.";
            foreach (var item in new UnityEngine.Object[] { nested.transform, view, title, hint, control })
                PrefabUtility.RecordPrefabInstancePropertyModifications(item);
            Save(root.gameObject, "AI_Tutor_VR");
        }

        private static GameObject BuildPanel(AITutorMessage user, AITutorMessage assistant)
        {
            var root = Node("AI_Tutor_Content", null);
            root.sizeDelta = new Vector2(650, 850);
            var body = Node("Body", root);
            Stretch(body, Vector2.zero, Vector2.one, new Vector2(0, 0), new Vector2(0, -57));
            Image(body, Color.white, rounded);
            var context = Block("Context", body, new Color32(230, 237, 246, 255), rounded);
            Top(context, 13, 54, 15, 15);
            Icon("Book", context, book, Navy, 20, 12, 0);
            var contextLabel = Label("ContextLabel", context, "Bước 1 — Đấu nối mạch điều khiển", 22, Ink);
            Inset(contextLabel.rectTransform, 44, 8, 0, 0);
            contextLabel.fontStyle = FontStyle.Bold;

            var conversation = Node("Conversation", body);
            Stretch(conversation, Vector2.zero, Vector2.one, new Vector2(15, 199), new Vector2(-15, -81));
            var viewport = Node("Viewport", conversation);
            Stretch(viewport, Vector2.zero, Vector2.one);
            Image(viewport, Color.clear, null, true);
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = Node("Messages", viewport);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(.5f, 1);
            content.sizeDelta = Vector2.zero;
            Vertical(content, new RectOffset(2, 5, 3, 4), 10, true);
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = conversation.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 36;

            var status = Label("Status", body, "Sẵn sàng nhận câu hỏi tiếp theo", 18, Gray, TextAnchor.MiddleCenter);
            Bottom(status.rectTransform, 151, 41, 18, 18);
            var line = Block("Divider", body, Border);
            Bottom(line, 145, 1, 16, 16);
            var microphone = Block("Microphone", body, Blue, rounded, true);
            Bottom(microphone, 35, 102, 15, 15);
            var hit = microphone.gameObject.AddComponent<PushToTalkButton>();
            var fill = Block("Fill", microphone, Blue, rounded);
            Inset(fill, 3, 3, 3, 3);
            var micIcon = Block("Icon", microphone, Color.white, mic);
            micIcon.GetComponent<Image>().type = UnityEngine.UI.Image.Type.Simple;
            micIcon.anchorMin = micIcon.anchorMax = new Vector2(.5f, 1);
            micIcon.pivot = new Vector2(.5f, 1);
            micIcon.sizeDelta = new Vector2(29, 29);
            micIcon.anchoredPosition = new Vector2(0, -8);
            var micTitle = Label("Title", microphone, "GIỮ CHUỘT ĐỂ NÓI", 25, Color.white, TextAnchor.MiddleCenter);
            micTitle.fontStyle = FontStyle.Bold;
            Top(micTitle.rectTransform, 40, 30, 10, 10);
            var micHint = Label("Hint", microphone, "Thả chuột để gửi câu hỏi", 17, Color.white, TextAnchor.MiddleCenter);
            Bottom(micHint.rectTransform, 8, 21, 10, 10);
            var control = Label("InteractionHint", body, "Giữ nút microphone bằng chuột để thử.", 17, Gray, TextAnchor.MiddleCenter);
            Bottom(control.rectTransform, 3, 29, 10, 10);

            var header = Block("Header", root, Navy, rounded);
            Top(header, 0, 58, 0, 0);
            Icon("AI", header, robot, Color.white, 24, 16, 0);
            var title = Label("Title", header, "AI Tutor", 27, Color.white);
            title.fontStyle = FontStyle.Bold;
            Inset(title.rectTransform, 50, 60, 0, 0);
            var mode = Label("Mode", header, "", 16, new Color32(205, 227, 255, 255), TextAnchor.MiddleRight);
            Inset(mode.rectTransform, 135, 56, 0, 0);
            mode.gameObject.SetActive(false);
            var toggleRect = Block("Toggle", header, new Color32(43, 82, 128, 255), rounded, true);
            toggleRect.anchorMin = toggleRect.anchorMax = new Vector2(1, .5f);
            toggleRect.pivot = new Vector2(1, .5f);
            toggleRect.sizeDelta = new Vector2(44, 42);
            toggleRect.anchoredPosition = new Vector2(-7, 0);
            var toggle = toggleRect.gameObject.AddComponent<Button>();
            var glyph = Label("Glyph", toggleRect, "−", 28, Color.white, TextAnchor.MiddleCenter);
            Stretch(glyph.rectTransform, Vector2.zero, Vector2.one);

            var view = root.gameObject.AddComponent<AITutorPanelView>();
            Bind(view, ("contextLabel", contextLabel), ("statusLabel", status), ("micTitle", micTitle),
                ("micHint", micHint), ("controlHint", control), ("toggleLabel", glyph), ("modeLabel", mode),
                ("toggle", toggle), ("body", body.gameObject), ("scroll", scroll), ("userMessage", user),
                ("assistantMessage", assistant), ("microphone", hit), ("microphoneFill", fill.GetComponent<Image>()),
                ("microphoneBorder", microphone.GetComponent<Image>()));
            return Save(root.gameObject, "AI_Tutor_Content");
        }

        private static AITutorMessage BuildMessage(bool assistant)
        {
            string name = assistant ? "AssistantMessage" : "UserMessage";
            var root = Node(name, null);
            var group = root.gameObject.AddComponent<HorizontalLayoutGroup>();
            group.spacing = 9;
            group.childAlignment = TextAnchor.UpperLeft;
            group.childControlWidth = group.childControlHeight = true;
            group.childForceExpandWidth = group.childForceExpandHeight = false;
            var icon = Block("RoleIcon", root, assistant ? Navy : Blue, assistant ? robot : person);
            icon.GetComponent<Image>().type = UnityEngine.UI.Image.Type.Simple;
            var iconSize = icon.gameObject.AddComponent<LayoutElement>();
            iconSize.preferredWidth = iconSize.preferredHeight = 23;
            var bubble = Block("Bubble", root, assistant ? new Color32(239, 243, 248, 255) : new Color32(218, 233, 255, 255), rounded);
            bubble.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            Vertical(bubble, new RectOffset(13, 13, 10, 10), 7, false);
            var text = Label("Message", bubble, "", 23, Ink, TextAnchor.UpperLeft);
            text.verticalOverflow = VerticalWrapMode.Overflow;
            RectTransform source = null;
            Text sourceText = null;
            if (assistant)
            {
                source = Node("Sources", bubble);
                Vertical(source, new RectOffset(0, 0, 2, 0), 5, false);
                var line = Block("SourceDivider", source, Border);
                line.gameObject.AddComponent<LayoutElement>().preferredHeight = 1;
                sourceText = Label("Reference", source, "", 18, Gray, TextAnchor.UpperLeft);
                sourceText.verticalOverflow = VerticalWrapMode.Overflow;
            }
            Bind(root.gameObject.AddComponent<AITutorMessage>(), ("message", text),
                ("sourceRow", source != null ? source.gameObject : null), ("sourceText", sourceText));
            return Save(root.gameObject, name).GetComponent<AITutorMessage>();
        }

        private static GameObject Save(GameObject root, string name)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, Root + "/Prefabs/" + name + ".prefab");
            UnityEngine.Object.DestroyImmediate(root);
            if (!prefab) throw new IOException("Không tạo được " + name);
            return prefab;
        }

        private static void CopyFont(string file)
        {
            var target = Root + "/Fonts/" + file;
            if (!File.Exists(target) && !AssetDatabase.CopyAsset("Assets/TextMesh Pro/Fonts/" + file, target))
                throw new IOException("Không sao chép được font " + file);
        }

        private static void Bind(Component component, params (string field, UnityEngine.Object value)[] fields)
        {
            var so = new SerializedObject(component);
            foreach (var (field, value) in fields) so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static RectTransform Node(string name, RectTransform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            if (parent) rect.SetParent(parent, false);
            return rect;
        }

        private static Image Image(RectTransform rect, Color color, Sprite sprite, bool raycast = false)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.sprite = sprite;
            image.type = sprite == rounded && sprite != null ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            image.raycastTarget = raycast;
            return image;
        }

        private static RectTransform Block(string name, RectTransform parent, Color color, Sprite sprite = null, bool raycast = false)
        {
            var rect = Node(name, parent);
            Image(rect, color, sprite, raycast);
            return rect;
        }

        private static Text Label(string name, RectTransform parent, string value, int size, Color color,
            TextAnchor align = TextAnchor.MiddleLeft)
        {
            var text = Node(name, parent).gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.text = value;
            text.alignment = align;
            text.supportRichText = false;
            text.raycastTarget = false;
            return text;
        }

        private static void Icon(string name, RectTransform parent, Sprite sprite, Color color, float size, float x, float y)
        {
            var rect = Block(name, parent, color, sprite);
            rect.anchorMin = rect.anchorMax = new Vector2(0, .5f);
            rect.pivot = new Vector2(0, .5f);
            rect.sizeDelta = new Vector2(size, size);
            rect.anchoredPosition = new Vector2(x, y);
        }

        private static void Stretch(RectTransform rect, Vector2 min, Vector2 max, Vector2 offsetMin = default, Vector2 offsetMax = default)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }
        private static void Inset(RectTransform rect, float left, float right, float top, float bottom) =>
            Stretch(rect, Vector2.zero, Vector2.one, new Vector2(left, bottom), new Vector2(-right, -top));
        private static void Top(RectTransform rect, float top, float height, float left, float right) =>
            Stretch(rect, new Vector2(0, 1), Vector2.one, new Vector2(left, -top-height), new Vector2(-right, -top));
        private static void Bottom(RectTransform rect, float bottom, float height, float left, float right) =>
            Stretch(rect, Vector2.zero, new Vector2(1, 0), new Vector2(left, bottom), new Vector2(-right, bottom+height));

        private static void Vertical(RectTransform rect, RectOffset padding, int spacing, bool expandWidth)
        {
            var layout = rect.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = padding;
            layout.spacing = spacing;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = expandWidth;
            layout.childForceExpandHeight = false;
        }

        private static Sprite Raster(string name, Func<float, float, float> opacity, bool sliced = false)
        {
            string path = Root + "/Sprites/" + name + ".png";
            var texture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            var pixels = new Color32[64 * 64];
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                    pixels[y*64+x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(opacity(x-31.5f, y-31.5f))));
            texture.SetPixels32(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100;
            importer.spriteBorder = sliced ? new Vector4(15, 15, 15, 15) : Vector4.zero;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static float Line(float x, float y, float ax, float ay, float bx, float by, float width = 3.2f)
        {
            var direction = new Vector2(bx-ax, by-ay);
            var point = new Vector2(x-ax, y-ay);
            float t = Mathf.Clamp01(Vector2.Dot(point, direction) / direction.sqrMagnitude);
            return Mathf.Clamp01(width + .5f - (point - direction*t).magnitude);
        }

        private static float Ring(float x, float y, float cx, float cy, float radius) =>
            Mathf.Clamp01(2.6f - Mathf.Abs(new Vector2(x-cx, y-cy).magnitude - radius));
        private static float Robot(float x, float y) => Mathf.Max(Ring(Mathf.Max(0, Mathf.Abs(x)-10), Mathf.Max(0, Mathf.Abs(y)-6), 0, 0, 12),
            Line(x,y,0,19,0,25), Line(x,y,-8,-2,-8,2), Line(x,y,8,-2,8,2));
        private static float Microphone(float x, float y) => Mathf.Max(
            Ring(x, Mathf.Max(0, Mathf.Abs(y-7)-8), 0, 0, 7),
            y < 1 ? Ring(x,y,0,0,15) : 0,
            Line(x,y,0,-15,0,-24), Line(x,y,-7,-24,7,-24));
        private static float Person(float x, float y) => Mathf.Max(Ring(x,y,0,11,9), y >= -19 ? Ring(x,y,0,-20,18) : 0);
        private static float Book(float x, float y) => Mathf.Max(
            Line(x,y,0,-19,0,13), Line(x,y,-21,19,-21,-13), Line(x,y,21,19,21,-13),
            Line(x,y,-21,19,0,13), Line(x,y,21,19,0,13),
            Line(x,y,-21,-13,0,-19), Line(x,y,21,-13,0,-19));
    }
}
