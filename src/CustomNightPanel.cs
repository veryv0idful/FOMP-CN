using System.Reflection;
using CustomNight.Util;
using CustomNight.Util.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CustomNight;

using static CustomNightManager;
using static UiUtil;

#if MELON
[RegisterTypeInIl2Cpp]
#endif

public class CustomNightPanel(IntPtr handle) : MonoBehaviour(handle)
{
    public static CustomNightPanel Instance { get; private set; }

    public Transform RootTransform => RootCanvas.transform;
    public Canvas RootCanvas { get; private set; }
    private CanvasScaler _canvasScalar;
    private GraphicRaycaster _canvasRayCaster;
    public Text TabTitle { get; private set; }

    public SettingType CurrentShownType { get; private set; } = SettingType.AI;
    public bool Shown { get; private set; } = false;
    public RectTransform Content { get; private set; }

    static private AudioClip _blip;
    private VerticalLayoutGroup _contentlayout;

    public static void Init()
    {
        if (Instance) return;
        GameObject go = new("CustomNightPanel");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<CustomNightPanel>();
        
        foreach (AnimatronicID id in AiManager.AnimatronicIDs)
        {
            AnimatronicProfile profile = id.GetProfile();
            ResourceUtil.LoadEmbeddedSprite($"CustomNight.assets.{profile.IconName ?? id.ToString()}.png");
        }
    }

    public void BuildUI()
    {
        RootCanvas = gameObject.AddComponent<Canvas>();
        _canvasScalar = gameObject.AddComponent<CanvasScaler>();
        _canvasRayCaster = gameObject.AddComponent<GraphicRaycaster>();
        
        RootCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        RootCanvas.sortingOrder = 666;

        _canvasScalar.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        _canvasScalar.referenceResolution = new(1920, 1080);
        _canvasScalar.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        _canvasScalar.matchWidthOrHeight = 0.5f;
        
        
        Image background = RootTransform.CreateImage("BackGround");
        background.rectTransform.SetAnchors(new(0.2f, 0.2f), new(0.8f, 0.8f));
        background.color = new(0.2f,0.2f,0.2f);
        
        Content = RootTransform.CreateUIObject("TabContent");
        Content.SetAnchors(new(0.2f, 0.2f), new(0.8f, 0.8f),new(10,10),new(-10,-110));
        Content.gameObject.AddComponent<Image>().color = new(0f,0f,0f,0.6f);
        
        _contentlayout = Content.gameObject.AddComponent<VerticalLayoutGroup>();
        _contentlayout.padding = new()
        {
            left = 10,
            right = 10,
            top = 10,
            bottom = 10
        };
        _contentlayout.spacing = 5;
        _contentlayout.childAlignment = TextAnchor.UpperLeft;
        _contentlayout.childControlWidth = true;
        _contentlayout.childControlHeight = true;
        
        Image titleBackGround = background.transform.CreateImage("Tab Title Background", new Color(0f, 0f, 0f, 0.6f));
        titleBackGround.rectTransform.pivot = new(0.5f, 1);
        titleBackGround.rectTransform.SetAnchors(new(0, 1), new(1, 1), new(10, -100), new(-10, -10));

        TabTitle = titleBackGround.transform.CreateText("Tab Title", CurrentShownType.ToString(),48);
        TabTitle.rectTransform.SetAnchors(Vector2.zero, Vector2.one); 
        TabTitle.alignment = TextAnchor.MiddleCenter;
        
        Button leftButton = titleBackGround.transform.CreateButton("Prev Button","<", 40);
                                                                  leftButton.GetComponent<RectTransform>().SetAnchors(new(0, 0), new(0, 1), new(10, 10), new(90, -10));
        leftButton.GetComponent<Image>().color = new(1, 1, 1, 0.2f);

        Button rightButton = titleBackGround.transform.CreateButton("Next Button",">", 40);
        rightButton.GetComponent<RectTransform>().SetAnchors(new(1, 0), new(1, 1), new(-90, 10), new(-10, -10));
        rightButton.GetComponent<Image>().color = new(1, 1, 1, 0.2f);
        
        leftButton.AddHoldRepeat(HeldTime => SwitchTab(false));
        rightButton.AddHoldRepeat(HeldTime => SwitchTab(true));
    }
    public void SwitchTab(bool next)
    {
        int count = Enum.GetValues(typeof(SettingType)).Length;
        int index = (int)CurrentShownType + (next ? 1 : -1);

        CurrentShownType = (SettingType)((index + count) % count);

        TabTitle.text = CurrentShownType.ToString();
        if (_blip == null)
            _blip = ResourceUtil.GetEmbeddedAudioClip("CustomNight.assets.blip.wav", "BLIP");
        _blip.PlayAudioClip();
        RefreshContent(); 
    }
    
    private void BuildSettingsForTab(SettingType tab)
    {
        _contentlayout.childForceExpandHeight = false;

        foreach ((FieldInfo field, SettingAttribute attr) in CustomNightSettings.Settings)
        {
            if (attr.Type != tab) continue;

            BuildField(Content.transform, attr.Name,
                () => attr.Read(field, NightSettings),
                v => attr.Write(field, NightSettings, v),
                attr.Min, attr.Max, attr.Step, attr.IsToggle(field));
        }
    }

    public void RefreshContent()
    {
        ClearContent();
        if (CurrentShownType == SettingType.AI)
        {
            _contentlayout.childForceExpandHeight = false;
            _contentlayout.childAlignment = TextAnchor.UpperCenter;

            AnimatronicID[] ids = AiManager.AnimatronicIDs;
            int perRow = Mathf.CeilToInt(ids.Length / 2f);

            for (int i = 0; i < ids.Length; i += perRow)
            {
                RectTransform row = Content.CreateUIObject($"Row {i / perRow}");
                row.gameObject.AddComponent<LayoutElement>().preferredHeight = 250;

                HorizontalLayoutGroup hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                hlg.spacing = 5;
                hlg.childAlignment = TextAnchor.UpperCenter;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = false;
                hlg.childForceExpandHeight = false;

                for (int j = i; j < Math.Min(i + perRow, ids.Length); j++)
                    BuildAnimatronicField(row, ids[j]);
            }
        }
        else
        {
            _contentlayout.childForceExpandHeight = false;
            BuildSettingsForTab(CurrentShownType);
        }
    }

    public static void BuildAnimatronicField(Transform parent,AnimatronicID animatronicID)
    {
        AnimatronicProfile animatronicProfile = animatronicID.GetProfile();
        
        RectTransform root = parent.CreateImage(animatronicID.ToString(), new Color(0.2f, 0.2f, 0.2f)).rectTransform;
        LayoutElement le = root.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = 190;
        le.preferredHeight = 250;
        
        root.gameObject.AddComponent<LayoutElement>().preferredHeight = 250;

        Text Title = root.CreateText("Title", animatronicProfile.DisplayName ?? animatronicID.ToString(),25);
        Title.rectTransform.SetAnchors(new(0,1),new(1,1),new(0,-50),new(0,0));
        Title.alignment = TextAnchor.MiddleCenter;

        Image Icon = root.CreateImage("Icon");
        Icon.rectTransform.SetAnchors(new(0, 1), new(1, 1), new(0, -200), new(0, -50));
        Icon.sprite = ResourceUtil.LoadEmbeddedSprite($"CustomNight.assets.{animatronicProfile.IconName ?? animatronicID.ToString()}.png");

        int get() => NightSettings.GetAi(animatronicID);
        void set(int ai) => NightSettings.SetAi(animatronicID,ai);
        
        

        Button minus = root.CreateButton("Minus", "–", 28);
        minus.image.color = Color.red;
        minus.GetComponent<RectTransform>()
            .SetAnchors(new(0, 1), new(0, 1), new(0, -250), new(50, -200));

        Text value = root.CreateText("Value", "", 24);
        value.alignment = TextAnchor.MiddleCenter;
        value.rectTransform.GetComponent<RectTransform>()
            .SetAnchors(new(0, 1), new(1, 1), new(50, -250), new(-50, -200));

        Button plus = root.CreateButton("Plus", "+", 28);
        RectTransform plusRect = plus.GetComponent<RectTransform>();
        plusRect.pivot = new(1, 1);
        plusRect.SetAnchors(new(1, 1), new(1, 1), new(-50, -250), new(0, -200));
        plus.image.color = Color.green;
        
        

        void UpdateValue()
        {
            float v = get();
            value.text = v == -1 ? "Default" : v.ToString("0.##");
            
            if (NightSettings.GetAi(AnimatronicID.Freddy) == 1 &&
                NightSettings.GetAi(AnimatronicID.Bonnie) == 9 &&
                NightSettings.GetAi(AnimatronicID.Chica) == 8 &&
                NightSettings.GetAi(AnimatronicID.Foxy) == 7)
                NetworkManager.Singleton.SceneManager.LoadScene("CrashScreen",LoadSceneMode.Single);
        }

        minus.AddHoldRepeat(HeldTime => Step( HeldTime,-1));
        plus.AddHoldRepeat(HeldTime => Step(HeldTime,+1));
        UpdateValue();
        

        return;

        void Step(float heldTime, int dir)
        {
            if ((get() == animatronicProfile.MaxAi && dir > 0) || (get() == -1 && dir < 0)) return;
            int holdMultiplier = 1 << Math.Min((int)(heldTime / 0.5f), 6);
            int baseStep = Input.GetKey(KeyCode.LeftShift) ? 5 : 1;
            int step = baseStep * holdMultiplier;

            set(Mathf.Clamp(get() + dir * step, -1, animatronicProfile.MaxAi));
            UpdateValue();

            if (_blip == null)
                _blip = ResourceUtil.GetEmbeddedAudioClip("CustomNight.assets.blip.wav", "BLIP");
            _blip.PlayAudioClip();
        }


    }

    public static void BuildField(Transform parent, string name, Func<float> get, Action<float> set,
        float min, float max, float increment, bool isBool = false, float rowHeight = 40)
    {
        RectTransform row = parent.CreateUIObject(name + " Row");
        row.gameObject.AddComponent<LayoutElement>().preferredHeight = rowHeight;


        Text label = row.CreateText("Label", name, 24);
        label.alignment = TextAnchor.MiddleLeft;
        label.rectTransform.SetAnchors(new(0,0),new(1,1));
        label.raycastTarget = false;

        Button minus = row.CreateButton("Minus", "–", 28);
        minus.image.color = Color.red;
        minus.GetComponent<RectTransform>()
            .SetAnchors(new(1, 0), new(1, 1), new(-190,0), new(-150,0));

        Text value = row.CreateText("Value", "", 24);
        value.alignment = TextAnchor.MiddleCenter;
        value.rectTransform.GetComponent<RectTransform>()
            .SetAnchors(new(1, 0), new(1, 1), new(-140,0), new(-60,0));

        Button plus = row.CreateButton("Plus", "+", 28);
        plus.GetComponent<RectTransform>()
            .SetAnchors(new(1, 0), new(1, 1), new(-50,0), new(-10,0));
        plus.image.color = Color.green;
        

        void UpdateValue()
        {
            float v = get();
            value.text = isBool ? (v == 1 ? "True" : "False") : v == -1 ? "Default" : v.ToString("0.##");
        }

        minus.AddHoldRepeat(HeldTime => Step( HeldTime,-1));
        plus.AddHoldRepeat(HeldTime => Step(HeldTime,+1));
        UpdateValue();
        return;

        void Step(float heldTime, int dir)
        {
            if ((get() == max && dir > 0) || (get() == min && dir < 0)) return;
            int holdMultiplier = 1 << Math.Min((int)(heldTime / 0.5f), 6);
            float baseStep = Input.GetKey(KeyCode.LeftShift) ? increment * 5 : increment;
            float step = baseStep * holdMultiplier;

            set(Mathf.Clamp(get() + dir * step, min, max));
            UpdateValue();

            if (_blip == null)
                _blip = ResourceUtil.GetEmbeddedAudioClip("CustomNight.assets.blip.wav", "BLIP");
            _blip.PlayAudioClip();
        }
    }

    private void Update()
    {
        string SceneName = SceneManager.GetActiveScene().name;
        if (SceneName != "Lobby" || MultiplayerManager.Instance?.IsHost != true) Shown = false;
        RootCanvas.enabled = Shown;
        
        
        if (Input.GetKeyDown(KeyCode.Delete) && Shown)
        {
            ResetNightSettings();
            RefreshContent();
        }

        
        if (Input.GetKeyDown(KeyCode.F2) && SceneName == "Lobby")
        {
            Shown = !Shown;
            if (Shown) RefreshContent();
        }
    }

    private void Awake()
    {
        BuildUI();
    }

    public void ClearContent()
    {
        for (int i = 0; i < Content.transform.childCount; i++)
        {
            Transform child = Content.transform.GetChild(i);
            Destroy(child.gameObject);
        }
    }



}


