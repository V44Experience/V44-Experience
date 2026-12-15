using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;

public class V44World : MonoBehaviour
{
    private Text clockText;
    private Text batteryText;
    private Transform appGridParent;
    private LineRenderer rightRay;
    private Transform rightHand;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadMethodType.AfterSceneLoad)]
    static void AutoStart()
    {
        GameObject root = new GameObject("V44SystemRoot");
        DontDestroyOnLoad(root);
        root.AddComponent<V44World>();
    }

    void Start()
    {
        BuildV44Environment();
        BuildXRRig();
        BuildV44CurvedUI();
        LoadInstalledQuestApps();
    }

    void BuildV44Environment()
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.12f, 0.14f, 0.18f);

        // Dark v44 Floor Grid
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        floor.transform.position = new Vector3(0, -0.05f, 0);
        floor.transform.localScale = new Vector3(16f, 0.05f, 16f);
        floor.GetComponent<Renderer>().material.color = new Color(0.06f, 0.07f, 0.09f);

        // Classic v44 Floating "Bubbles"
        UnityEngine.Random.InitState(44);
        for (int i = 0; i < 35; i++)
        {
            GameObject bubble = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(bubble.GetComponent<Collider>());
            Vector2 circle = UnityEngine.Random.insideUnitCircle.normalized * UnityEngine.Random.Range(4f, 14f);
            bubble.transform.position = new Vector3(circle.x, UnityEngine.Random.Range(0.5f, 6f), circle.y);
            float size = UnityEngine.Random.Range(0.15f, 0.65f);
            bubble.transform.localScale = Vector3.one * size;
            bubble.GetComponent<Renderer>().material.color = new Color(0.15f, 0.35f, 0.65f, 0.4f);
        }
    }

    void BuildXRRig()
    {
        GameObject rig = new GameObject("XROrigin");
        Camera cam = Camera.main != null ? Camera.main : new GameObject("MainCamera").AddComponent<Camera>();
        cam.transform.SetParent(rig.transform);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.03f, 0.04f, 0.06f);
        cam.nearClipPlane = 0.05f;

        GameObject handObj = new GameObject("RightController");
        handObj.transform.SetParent(rig.transform);
        rightHand = handObj.transform;

        rightRay = handObj.AddComponent<LineRenderer>();
        rightRay.startWidth = 0.008f;
        rightRay.endWidth = 0.003f;
        rightRay.material = new Material(Shader.Find("Sprites/Default"));
        rightRay.startColor = new Color(0.09f, 0.47f, 0.95f, 0.9f);
        rightRay.endColor = new Color(0.09f, 0.47f, 0.95f, 0.2f);
    }

    void BuildV44CurvedUI()
    {
        GameObject canvasObj = new GameObject("V44Canvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvasObj.AddComponent<CanvasScaler>();
        canvasObj.AddComponent<GraphicRaycaster>();

        RectTransform rt = canvas.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(1100, 620);
        rt.position = new Vector3(0, 1.35f, 1.8f);
        rt.localScale = Vector3.one * 0.0016f;

        // App Library Panel (Dark Slate #1C1E21)
        GameObject libraryPanel = CreatePanel(canvasObj.transform, "AppLibrary", new Vector2(0, 45), new Vector2(960, 460), new Color(0.11f, 0.12f, 0.13f, 0.96f));
        CreateText(libraryPanel.transform, "LibraryHeader", "Apps  •  All", 28, TextAnchor.MiddleLeft, new Vector2(0, 195), new Vector2(880, 45), Color.white);

        GameObject gridObj = new GameObject("AppGrid");
        gridObj.transform.SetParent(libraryPanel.transform, false);
        RectTransform gridRt = gridObj.AddComponent<RectTransform>();
        gridRt.anchoredPosition = new Vector2(0, -25);
        gridRt.sizeDelta = new Vector2(900, 360);
        GridLayoutGroup grid = gridObj.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(205, 85);
        grid.spacing = new Vector2(18, 18);
        appGridParent = gridObj.transform;

        // v44 Universal Menu Bottom Dock
        GameObject dockPanel = CreatePanel(canvasObj.transform, "UniversalDock", new Vector2(0, -245), new Vector2(860, 82), new Color(0.11f, 0.12f, 0.13f, 0.98f));
        clockText = CreateText(dockPanel.transform, "Clock", "12:00", 24, TextAnchor.MiddleLeft, new Vector2(-340, 0), new Vector2(140, 50), Color.white);
        batteryText = CreateText(dockPanel.transform, "Battery", "100%", 20, TextAnchor.MiddleLeft, new Vector2(-230, 0), new Vector2(100, 50), new Color(0.3f, 0.85f, 0.4f));
        CreateText(dockPanel.transform, "V44Title", "Oculus Quest v44", 22, TextAnchor.MiddleCenter, new Vector2(40, 0), new Vector2(260, 50), new Color(0.09f, 0.47f, 0.95f));
    }

    void LoadInstalledQuestApps()
    {
        List<(string name, string pkg)> apps = new List<(string, string)>();

#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (AndroidJavaClass up = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (AndroidJavaObject activity = up.GetStatic<AndroidJavaObject>("currentActivity"))
            using (AndroidJavaObject pm = activity.Call<AndroidJavaObject>("getPackageManager"))
            using (AndroidJavaObject pkgList = pm.Call<AndroidJavaObject>("getInstalledApplications", 0))
            {
                int count = pkgList.Call<int>("size");
                for (int i = 0; i < count; i++)
                {
                    using (AndroidJavaObject appInfo = pkgList.Call<AndroidJavaObject>("get", i))
                    {
                        string pkgName = appInfo.Get<string>("packageName");
                        using (AndroidJavaObject launchIntent = pm.Call<AndroidJavaObject>("getLaunchIntentForPackage", pkgName))
                        {
                            if (launchIntent != null && pkgName != Application.identifier)
                            {
                                string label = pm.Call<AndroidJavaObject>("getApplicationLabel", appInfo).Call<string>("toString");
                                apps.Add((label, pkgName));
                            }
                        }
                    }
                }
            }
        }
        catch (Exception e)
        {
            apps.Add(("Error: " + e.Message, ""));
        }
#else
        apps.Add(("Gorilla Tag (Demo)", "com.AnotherAxiom.GorillaTag"));
        apps.Add(("Beat Saber (Demo)", "com.beatgames.beatsaber"));
        apps.Add(("Browser (Demo)", "com.oculus.browser"));
#endif

        int maxShown = Mathf.Min(apps.Count, 12);
        for (int i = 0; i < maxShown; i++)
        {
            string appName = apps[i].name;
            string packageId = apps[i].pkg;
            GameObject btnObj = CreatePanel(appGridParent, appName, Vector2.zero, new Vector2(205, 85), new Color(0.18f, 0.20f, 0.23f, 1f));
            Button btn = btnObj.AddComponent<Button>();
            btn.onClick.AddListener(() => LaunchAndroidApp(packageId));
            CreateText(btnObj.transform, "Label", appName, 18, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(185, 70), Color.white);
        }
    }

    void LaunchAndroidApp(string packageName)
    {
        if (string.IsNullOrEmpty(packageName)) return;
#if UNITY_ANDROID && !UNITY_EDITOR
        using (AndroidJavaClass up = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
        using (AndroidJavaObject activity = up.GetStatic<AndroidJavaObject>("currentActivity"))
        using (AndroidJavaObject pm = activity.Call<AndroidJavaObject>("getPackageManager"))
        using (AndroidJavaObject intent = pm.Call<AndroidJavaObject>("getLaunchIntentForPackage", packageName))
        {
            if (intent != null) activity.Call("startActivity", intent);
        }
#endif
    }

    void Update()
    {
        if (clockText != null) clockText.text = DateTime.Now.ToString("h:mm tt");
        if (batteryText != null && SystemInfo.batteryLevel >= 0)
            batteryText.text = Mathf.RoundToInt(SystemInfo.batteryLevel * 100f) + "%";

        // Update Right Controller Position & Laser Ray
        InputDevice rightDev = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
        if (rightDev.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 pos))
            rightHand.localPosition = pos;
        if (rightDev.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion rot))
            rightHand.localRotation = rot;

        Vector3 origin = rightHand.position;
        Vector3 dir = rightHand.forward;
        rightRay.SetPosition(0, origin);
        rightRay.SetPosition(1, origin + dir * 4f);

        // Trigger Click on VR UI Buttons
        if (rightDev.TryGetFeatureValue(CommonUsages.triggerButton, out bool trigger) && trigger)
        {
            if (Physics.Raycast(origin, dir, out RaycastHit hit, 5f))
            {
                Button btn = hit.collider.GetComponent<Button>();
                if (btn != null) btn.onClick.Invoke();
            }
        }
    }

    GameObject CreatePanel(Transform parent, string name, Vector2 pos, Vector2 size, Color color)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        Image img = obj.AddComponent<Image>();
        img.color = color;
        BoxCollider col = obj.AddComponent<BoxCollider>();
        col.size = new Vector3(size.x, size.y, 4f);
        return obj;
    }

    Text CreateText(Transform parent, string name, string content, int fontSize, TextAnchor align, Vector2 pos, Vector2 size, Color color)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        Text t = obj.AddComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.text = content;
        t.fontSize = fontSize;
        t.alignment = align;
        t.color = color;
        return t;
    }
}
