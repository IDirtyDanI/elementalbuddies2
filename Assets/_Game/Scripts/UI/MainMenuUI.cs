using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

namespace ElementalBuddies
{
    // Hauptmenü (Szene MainMenu): Champion-Auswahl (seit 2026-11-09 eine Karte mit Pfeilen, MenuChampionCarousel; die
    // Kartenliste der Szene wird zur Laufzeit ausgeblendet), Detail-Panel mit Fähigkeiten, 3D-Vorschau (MenuChampionStage),
    // Spielen / Einstellungen / Erfolge / Beenden. Die Hierarchie baut der Editor-Builder (BuddyTD/Hauptmenü/Szene bauen).
    // Gesperrte Champions (Progression.IsChampionUnlocked) sind ansehbar, aber nicht spielbar. Sperren und Erfolge-Seite
    // beziehen sich auf die gewählte Schwierigkeitsstufe (Erfolge gelten pro Stufe, siehe Progression).
    public class MainMenuUI : MonoBehaviour
    {
        [System.Serializable]
        public class Card
        {
            public ChampionClass Class;
            public Button Button;
            public Image Frame;          // slot_card / slot_card_selected
            public Image PortraitBg;     // Plakette in Akzentfarbe
            public Image Portrait;       // ChampionDefinitionSO.Portrait (ausgeblendet, solange keins gesetzt ist)
            public TextMeshProUGUI Initial; // Platzhalter-Initiale ohne Porträt
            public TextMeshProUGUI Name;
            public TextMeshProUGUI Tagline;
            public Image Accent;         // Farbstreifen unten
            public Image Lock;           // Schloss über dem Porträt (nur bei gesperrtem Champion sichtbar)
        }

        [Header("Daten")]
        public ChampionDefinitionSO[] Champions = new ChampionDefinitionSO[0];
        public MenuChampionStage Stage;

        [Header("Karten")]
        public Card[] Cards = new Card[0];
        public Sprite CardNormalSprite, CardSelectedSprite;

        [Header("Detail-Panel")]
        public TextMeshProUGUI DetailName;
        public TextMeshProUGUI DetailTagline;
        public TextMeshProUGUI DetailDescription;
        public Image DetailAccent;
        public RectTransform AbilityContainer;
        [Tooltip("Inaktive Vorlage; Kinder: Icon (Image), KeyBadge/Key (TMP), Name (TMP), Desc (TMP).")]
        public GameObject AbilityRowTemplate;

        [Header("Hauptbuttons")]
        public Button PlayButton;
        public Button SettingsButton;
        public Button QuitButton;

        [Header("Einstellungen")]
        public GameObject SettingsPanel;
        public Button SettingsBackButton;
        public Slider MasterSlider, MusicSlider, SfxSlider;
        public TextMeshProUGUI MasterValue, MusicValue, SfxValue;
        public Toggle FullscreenToggle;

        [Header("Gesperrte Champions")]
        [Tooltip("Hinweiszeile über \"Spielen\" (Bedingung des gewählten, gesperrten Champions).")]
        public TextMeshProUGUI PlayLockHint;
        public Color LockedPortraitTint = new Color(0.36f, 0.36f, 0.38f, 1f);
        public Color LockedTextColor = new Color(0.55f, 0.2f, 0.12f);
        public Color LockedPlayTint = new Color(0.45f, 0.42f, 0.4f, 1f);
        [Tooltip("Ausgegraute Karte (Rahmen) eines gesperrten Champions.")]
        public Color LockedCardTint = new Color(0.62f, 0.62f, 0.62f, 1f);
        public Color LockedNameColor = new Color(0.3f, 0.3f, 0.3f, 1f);

        [Header("Erfolge")]
        public Button AchievementsButton;
        public GameObject AchievementsPanel;
        public Button AchievementsBackButton;
        public TextMeshProUGUI AchievementsCounter;
        [Tooltip("Überschrift im Banner (\"Erfolge – Normal\"); fehlt sie, wird Ribbon/Title im Panel gesucht.")]
        public TextMeshProUGUI AchievementsTitle;
        public ScrollRect AchievementsScroll;
        public RectTransform AchievementsContent;
        [Tooltip("Inaktive Vorlage; Kinder: MedalIcon, MedalFrame (Image), Title, Desc, Progress (TMP), Bar/BarFill (Image), RewardLabel, RewardName (TMP), RewardIcon (Image), Tiers/Tier1..3 (Image + Label) = Stufen-Marker L/N/S. Hintergrund = Image auf der Vorlage.")]
        public GameObject AchievementRowTemplate;
        public Color AchievedRowColor = new Color(1f, 0.93f, 0.72f, 1f);
        public Color OpenRowColor = new Color(0.9f, 0.87f, 0.82f, 1f);
        public Color LockedIconTint = new Color(0.42f, 0.42f, 0.45f, 1f);
        public Color AchievedBarColor = new Color(0.86f, 0.64f, 0.18f);
        public Color OpenBarColor = new Color(0.62f, 0.45f, 0.28f);
        [Tooltip("Stufen-Marker (L/N/S) einer Zeile: auf dieser Stufe erreicht bzw. nicht erreicht.")]
        public Color TierAchievedColor = new Color(0.86f, 0.64f, 0.18f);
        public Color TierOpenColor = new Color(0.6f, 0.58f, 0.55f, 0.75f);
        public Color TierAchievedTextColor = new Color(0.24f, 0.15f, 0.08f);
        public Color TierOpenTextColor = new Color(0.93f, 0.91f, 0.87f);

        [Header("Schwierigkeit")]
        [Tooltip("Segment-Knöpfe in der Reihenfolge von DifficultySO.All (Leicht, Normal, Schwer); Beschriftung = DisplayName.")]
        public Button[] DifficultyButtons = new Button[0];
        [Tooltip("Zeile unter den Knöpfen: Faktoren der gewählten Stufe (DifficultySO.EffectSummary). Teilt sich den Platz mit PlayLockHint.")]
        public TextMeshProUGUI DifficultyDescription;
        public Sprite DifficultySelectedSprite, DifficultySelectedHoverSprite;
        public Sprite DifficultyNormalSprite, DifficultyNormalHoverSprite;
        public Color DifficultySelectedTextColor = new Color(0.937f, 0.878f, 0.741f);
        public Color DifficultyNormalTextColor = new Color(0.239f, 0.149f, 0.078f);

        // Ersatz-Vorschaubild einer Map (falls MapDefinitionSO.Preview leer ist), per Id
        [System.Serializable]
        public class MapPreviewEntry
        {
            public string Id;
            public Sprite Sprite;
        }

        [Header("Map (Walddorf, Paket C-Menü)")]
        [Tooltip("Zeile der Map-Kacheln zwischen Champion-Karten und Schwierigkeit; die Kacheln entstehen zur Laufzeit aus MapRegistry.All.")]
        public RectTransform MapSelect;
        [Tooltip("Inaktive Vorlage einer Map-Kachel (Button, Rahmen = Holz/Pergament); Kinder: Thumb (RawImage, füllt die Kachel), Lock (Image), Name (TMP), Sub (TMP) auf dem Caption-Band.")]
        public GameObject MapTileTemplate;
        [Tooltip("Ersatzbilder je Map-Id (MapPreviewRenderer schreibt Assets/_Game/UI/Maps/map_preview_<id>.png).")]
        public MapPreviewEntry[] MapPreviews = new MapPreviewEntry[0];
        public Sprite MapPreviewPlaceholder;
        public float MapTileGap = 12f;
        [Tooltip("Vorschaubild nicht gewählter (freier) Maps leicht abgedunkelt, damit die Wahl auffällt.")]
        public Color MapUnselectedThumbTint = new Color(0.66f, 0.66f, 0.66f, 1f);
        public Color MapLockedThumbTint = new Color(0.42f, 0.42f, 0.44f, 1f);
        public Color MapNameColor = new Color(0.98f, 0.93f, 0.8f);
        public Color MapSubColor = new Color(1f, 0.88f, 0.7f);
        public Color MapLockedSubColor = new Color(1f, 0.66f, 0.5f);
        [Tooltip("Caption-Band nicht gewählter Maps (gewählte: Holz-Sprite der Schwierigkeit).")]
        public Color MapBandColor = new Color(0.08f, 0.05f, 0.03f, 0.66f);

        [Header("Übergang")]
        [Tooltip("Schwarzer Vollbild-Überblender (Alpha 0..1) beim Spielstart.")]
        public CanvasGroup Fader;
        public float FadeTime = 0.45f;

        // Eine Zeile der Lobby-Spielerliste
        [System.Serializable]
        public class LobbyRow
        {
            public GameObject Root;
            public Image Background;
            public Image PortraitBg;     // Plakette in Akzentfarbe
            public Image Portrait;
            public TextMeshProUGUI Initial;
            public TextMeshProUGUI Name;
            public TextMeshProUGUI Champion;
            public TextMeshProUGUI State;     // "Bereit" / "wählt …"
            public GameObject HostBadge;
        }

        [Header("Mehrspieler")]
        public Button HostButton;
        public Button JoinButton;
        [Tooltip("Hinweiszeile im Hauptmenü (Trennungsgrund, Fehler).")]
        public TextMeshProUGUI NetMessage;
        [Tooltip("Wird in der Lobby ausgeblendet (die Lobby nutzt denselben Platz).")]
        public GameObject DetailPanel;

        [Tooltip("Modales Panel: Raumcode eingeben.")]
        public GameObject JoinPanel;
        public TMP_InputField JoinCodeInput;
        public Button JoinConfirmButton, JoinBackButton;
        [Tooltip("Verdeckter Test-Weg: direkter Host (LAN/IP).")]
        public Button LanHostButton;
        public TextMeshProUGUI JoinStatus;

        [Tooltip("Lobby (anstelle des Detail-Panels).")]
        public GameObject LobbyPanel;
        public TextMeshProUGUI LobbyCodeLabel, LobbyCodeText;
        public Button CopyCodeButton;
        public TextMeshProUGUI LobbyStatus;
        public TextMeshProUGUI LobbyDifficultyText;
        public LobbyRow[] LobbyRows = new LobbyRow[0];
        public TMP_InputField LobbyNameInput;
        public Button ReadyButton, StartButton, LeaveButton;
        public Color ReadyColor = new Color(0.24f, 0.48f, 0.15f);
        public Color NotReadyColor = new Color(0.5f, 0.4f, 0.3f);
        public Color EmptyRowColor = new Color(1f, 1f, 1f, 0.45f);

        private const string PrefFullscreen = "fullscreen";
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private static readonly string[] ElementNames = { "Feuer", "Eis", "Erde", "Licht" };
        private static readonly string[] ElementColors = { "#c2461e", "#2f7fb5", "#5f7d2a", "#b8860b" };

        private ChampionClass _selected;
        private readonly List<GameObject> _rows = new List<GameObject>();
        private readonly List<GameObject> _achievementRows = new List<GameObject>();
        private readonly List<AchievementDefinition> _reqBuffer = new List<AchievementDefinition>();
        private TextMeshProUGUI _playLabel;
        private string _playLabelText;
        private Color _taglineColor, _detailTaglineColor;
        private bool _colorsCached;
        private bool _initialized;
        private bool _loading;

        public ChampionClass Selected { get { return _selected; } }

        // Champion-Auswahl als Karte mit Pfeilen (MenuChampionCarousel, zur Laufzeit; ersetzt die Kartenliste)
        private MenuChampionCarousel _carousel;
        public MenuChampionCarousel Carousel => _carousel;
        // Farben der Kartenschrift (vor dem Ausgrauen gesperrter Champions gemerkt)
        public Color CardNameColor { get { CacheColors(); return _nameColor; } }
        public Color CardTaglineColor { get { CacheColors(); return _taglineColor; } }

        void Start()
        {
            Init();
            InitNetwork();
        }

        // Öffentlich, damit der Editor die Szene ohne Play-Mode befüllen kann (Vorschau-Renders)
        public void Init()
        {
            // Rückweg aus dem Spiel: Pause/Zeitlupe dürfen nicht hängen bleiben
            if (Application.isPlaying)
            {
                Time.timeScale = 1f;
                AudioListener.pause = false;
            }

            if (!_initialized)
            {
                _initialized = true;
                AddMissingChampions(); // z. B. Schamane: Karte + Sockel zur Laufzeit, die Szene bleibt unverändert
                for (int i = 0; i < Cards.Length; i++)
                {
                    var card = Cards[i];
                    if (card == null || card.Button == null) continue;
                    ChampionClass c = card.Class;
                    card.Button.onClick.AddListener(() => Select(c, false));
                }
                if (PlayButton != null) PlayButton.onClick.AddListener(Play);
                if (SettingsButton != null) SettingsButton.onClick.AddListener(() => ShowSettings(true));
                if (QuitButton != null) QuitButton.onClick.AddListener(Quit);
                if (SettingsBackButton != null) SettingsBackButton.onClick.AddListener(() => ShowSettings(false));
                if (AchievementsButton != null) AchievementsButton.onClick.AddListener(() => ShowAchievements(true));
                if (AchievementsBackButton != null) AchievementsBackButton.onClick.AddListener(() => ShowAchievements(false));
                for (int i = 0; i < DifficultyButtons.Length; i++)
                {
                    if (DifficultyButtons[i] == null) continue;
                    int idx = i;
                    DifficultyButtons[i].onClick.AddListener(() => SelectDifficulty(idx));
                }
                InitSettings();
            }

            EnsureClickable();
            if (AbilityRowTemplate != null) AbilityRowTemplate.SetActive(false);
            if (AchievementRowTemplate != null) AchievementRowTemplate.SetActive(false);
            CacheColors();
            if (Fader != null)
            {
                Fader.alpha = 0f;
                Fader.blocksRaycasts = false;
            }
            FillCards();
            if (Stage != null) Stage.SpawnPreviews(Champions);
            ShowSettings(false);
            ShowAchievements(false);
            // Gespeicherte Wahl gesperrt (z. B. nach dem Zurücksetzen der Erfolge) → Magier vorwählen
            ChampionClass start = GameSession.SelectedChampion;
            if (IsLocked(start)) start = ChampionClass.Mage;
            RefreshDifficulty();
            InitMaps();
            if (_carousel == null) _carousel = MenuChampionCarousel.Attach(this); // Karte mit Pfeilen statt Liste
            Select(start, true);
            MainMenuMeta.Attach(this); // Nächstes Ziel, Belagerungsstufe, Kodex (Plan Fesselung E3/E4/E6)
            KeyBindingsMenu.Attach(this); // Einstellungen → Tastaturbelegung (Touch: entfällt)
            ShopUI.Attach(this); // Knopf „Shop“ + Shop-Seite (Skins), zur Laufzeit gebaut
            RunHistoryMenu.Attach(this); // Knopf „Bestenliste“ + Seite mit den eigenen Läufen, zur Laufzeit gebaut
            if (Application.isPlaying && MobilePlatform.TouchMode) ApplyTouch();
        }

        // Touch (Paket U): alles ist ohnehin per Knopf bedienbar (Champion-Karten, Schwierigkeit, Map-Kacheln, Zurück-Knöpfe,
        // Kodex-Reiter). Hier nur die Tasten-Hinweise ausblenden und den Vollbild-Schalter (gibt es mobil nicht) entfernen.
        private bool _touchApplied;
        private void ApplyTouch()
        {
            if (_touchApplied) return;
            _touchApplied = true;
            var hint = MobileUi.FindDeep(transform, "KeyHint"); // „←/→ oder 1–4 … Q/E … Enter … Esc“
            if (hint != null) hint.gameObject.SetActive(false);
            // Erfolge-Seite (und ihre Kopie, der Kodex): „… · Q/E: Stufe“
            foreach (var t in GetComponentsInChildren<TextMeshProUGUI>(true))
                if (t.text != null && t.text.Contains("Q/E")) t.text = t.text.Replace(" · Q/E: Stufe", "").Replace("  ·  Q/E: Stufe", "");
            if (FullscreenToggle != null && FullscreenToggle.transform.parent != null)
                FullscreenToggle.transform.parent.gameObject.SetActive(false);
            // iOS: Apps beenden sich nicht selbst (App-Review). Der Knopf bleibt im Layout (Shop/Kodex richten sich
            // nach ihm und übernehmen seine Sichtbarkeit), ist aber unsichtbar und nicht anklickbar.
            if (Application.platform == RuntimePlatform.IPhonePlayer && QuitButton != null)
            {
                var cg = QuitButton.GetComponent<CanvasGroup>();
                if (cg == null) cg = QuitButton.gameObject.AddComponent<CanvasGroup>();
                cg.alpha = 0f;
                cg.interactable = false;
                cg.blocksRaycasts = false;
            }
            if (JoinCodeInput != null)
            {
                // Bildschirmtastatur: Raumcode = Großbuchstaben/Ziffern, keine Autokorrektur
                JoinCodeInput.keyboardType = TouchScreenKeyboardType.ASCIICapable;
                JoinCodeInput.shouldHideMobileInput = false;
            }
        }

        void OnEnable()
        {
            Progression.OnProgressChanged += HandleProgressChanged;
            KeyBindings.OnBindingsChanged += HandleBindingsChanged;
        }

        void OnDisable()
        {
            Progression.OnProgressChanged -= HandleProgressChanged;
            KeyBindings.OnBindingsChanged -= HandleBindingsChanged;
        }

        // Tastaturbelegung geändert → Tasten in der Fähigkeitenliste des Detail-Panels neu beschriften
        private void HandleBindingsChanged()
        {
            if (!_initialized) return;
            var def = Def(_selected);
            if (def != null) FillAbilities(def);
        }

        // Erfolge geändert (z. B. Editor-Menü "Alle freischalten") → Sperren und Erfolge-Seite aktualisieren
        private void HandleProgressChanged()
        {
            if (!_initialized) return;
            RefreshLocks();
            if (AchievementsPanel != null && AchievementsPanel.activeSelf) FillAchievements();
        }

        void Update()
        {
            UpdateNetwork();
            if (_loading) return;
            if (ShopUI.IsOpen) return; // Shop-Seite offen: eigene Tasten (Esc, Reiter), Menü-Tasten pausieren
            HandleGamepad();

            var kb = Keyboard.current;
            if (kb == null) return;

            if (_view == NetView.Join)
            {
                if (kb.escapeKey.wasPressedThisFrame && !_connecting) SetView(NetView.Main);
                return; // Eingabefeld hat den Fokus (Enter = onSubmit)
            }
            if (_view == NetView.Lobby)
            {
                if (LobbyNameInput != null && LobbyNameInput.isFocused) return;
                // Schwierigkeit wählt nur der Host
                if (Net.IsRunning && Net.Manager.IsServer)
                {
                    if (kb.qKey.wasPressedThisFrame) { SelectDifficulty(DifficultyIndex() - 1); return; }
                    if (kb.eKey.wasPressedThisFrame) { SelectDifficulty(DifficultyIndex() + 1); return; }
                    if (kb.mKey.wasPressedThisFrame) { CycleMap(kb.shiftKey.isPressed ? -1 : 1); return; }
                }
                HandleChampionKeys(kb);
                return;
            }

            // Tastaturbelegung offen oder Taste wird gerade neu belegt: Esc/Enter/Q/E gehören dorthin
            if (KeyBindingsMenu.HandleKeys(kb)) return;
            if (SettingsPanel != null && SettingsPanel.activeSelf)
            {
                if (kb.escapeKey.wasPressedThisFrame) ShowSettings(false);
                return;
            }
            if (MainMenuMeta.HandleKeys(kb)) return;
            if (RunHistoryMenu.HandleKeys(kb)) return;
            if (AchievementsPanel != null && AchievementsPanel.activeSelf)
            {
                if (kb.escapeKey.wasPressedThisFrame) ShowAchievements(false);
                // Stufe auch auf der Erfolge-Seite wechseln (Liste zeigt den Stand der gewählten Stufe)
                else if (kb.qKey.wasPressedThisFrame) SelectDifficulty(DifficultyIndex() - 1);
                else if (kb.eKey.wasPressedThisFrame) SelectDifficulty(DifficultyIndex() + 1);
                return;
            }

            // Enter startet direkt – unabhängig davon, ob der Spielen-Button gerade ausgewählt ist
            if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
            {
                Play();
                return;
            }

            // Schwierigkeit per Tastatur: Q leichter, E schwerer (ohne Umlauf)
            if (kb.qKey.wasPressedThisFrame) { SelectDifficulty(DifficultyIndex() - 1); return; }
            if (kb.eKey.wasPressedThisFrame) { SelectDifficulty(DifficultyIndex() + 1); return; }
            // Map per Tastatur: M nächste, Umschalt+M vorige (M liegt auf QWERTZ und QWERTY gleich)
            if (kb.mKey.wasPressedThisFrame) { CycleMap(kb.shiftKey.isPressed ? -1 : 1); return; }

            HandleChampionKeys(kb);
        }

        // Champion per Tastatur blättern: ←/→ oder A/D, endlos (die Zifferntasten entfallen seit der Auswahl-Karte).
        // Nur ohne Text-Eingabe (Raumcode, Name); Overlays haben in Update schon vorher zurückgegeben.
        private void HandleChampionKeys(Keyboard kb)
        {
            if (TextInputFocused()) return;
            if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) Step(-1);
            else if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) Step(1);
        }

        private static bool TextInputFocused()
        {
            var es = EventSystem.current;
            var go = es != null ? es.currentSelectedGameObject : null;
            var input = go != null ? go.GetComponent<TMP_InputField>() : null;
            return input != null && input.isFocused;
        }

        // Blättern um delta (±1) mit Umlauf; Bühne animiert in derselben Richtung
        public void Step(int delta)
        {
            if (Champions.Length == 0 || delta == 0) return;
            int next = ChampionCarouselRules.Step(IndexOf(_selected), delta, Champions.Length);
            if (Application.isPlaying) GameAudio.Play(SfxId.UiClick);
            Select(ClassAt(next), false, delta > 0 ? 1 : -1);
        }

        // Hauptbildschirm bzw. Lobby ohne Overlay, Text-Eingabe oder Spielstart: Champion darf gewechselt werden
        // (MenuChampionCarousel: Wischen)
        public bool CanBrowseChampions =>
            _initialized && !_loading && !ShopUI.IsOpen && _view != NetView.Join && !KeyBindingsMenu.IsOpen
            && !MainMenuMeta.IsCodexOpen && !RunHistoryMenu.IsOpen && (SettingsPanel == null || !SettingsPanel.activeSelf)
            && (AchievementsPanel == null || !AchievementsPanel.activeSelf) && !TextInputFocused();

        // Alle Bedienelemente müssen Raycasts empfangen (Absicherung, falls die Szene ohne Raycast-Ziele gebaut wurde)
        private void EnsureClickable()
        {
            foreach (var sel in GetComponentsInChildren<Selectable>(true))
            {
                if (sel.targetGraphic != null) sel.targetGraphic.raycastTarget = true;
                var slider = sel as Slider;
                if (slider != null)
                {
                    var bg = slider.transform.Find("Background");
                    var bgImg = bg != null ? bg.GetComponent<Graphic>() : null;
                    if (bgImg != null) bgImg.raycastTarget = true;
                }
            }
        }

        // ---------------- Champion-Auswahl ----------------

        // Champions aus Resources/ChampionRoster, die in der Szene noch fehlen (Schamane, 2026-11-09), zur Laufzeit ergänzen:
        // Definition anhängen, Karte als Kopie der letzten Karte (Daten setzt FillCards) und die linke Spalte für 5 Karten
        // neu verteilen. Die Bühne (MenuChampionStage) legt fehlende Sockel in SpawnPreviews selbst an. Szene bleibt unverändert.
        private void AddMissingChampions()
        {
            if (!Application.isPlaying) return; // Edit-Modus (Vorschau-Renders des Builders): Szene nicht verändern
            var roster = ChampionRosterSO.Load();
            if (roster == null || roster.Champions == null) return;
            var defs = new List<ChampionDefinitionSO>(Champions);
            bool added = false;
            foreach (var d in roster.Champions)
                if (d != null && Def(d.Class) == null) { defs.Add(d); added = true; }
            if (added)
            {
                defs.Sort((a, b) => a == null || b == null ? 0 : ((int)a.Class).CompareTo((int)b.Class));
                Champions = defs.ToArray();
            }

            var cards = new List<Card>(Cards);
            Card template = cards.Count > 0 ? cards[cards.Count - 1] : null;
            if (template == null || template.Button == null) return;
            int origCount = cards.Count;
            var top = (RectTransform)cards[0].Button.transform;
            var last = (RectTransform)template.Button.transform;
            float spanTop = top.anchoredPosition.y;                                // Oberkante 1. Karte (Pivot oben)
            float spanBottom = last.anchoredPosition.y - last.sizeDelta.y;           // Unterkante letzte Karte
            float origStep = cards.Count > 1 ? ((RectTransform)cards[0].Button.transform).anchoredPosition.y - ((RectTransform)cards[1].Button.transform).anchoredPosition.y : last.sizeDelta.y + 6f;
            float origGap = Mathf.Max(4f, origStep - last.sizeDelta.y);
            foreach (var d in Champions)
            {
                if (d == null || CardOf(d.Class) != null) continue;
                var go = Instantiate(template.Button.gameObject, template.Button.transform.parent);
                go.name = "Card_" + d.Class;
                go.transform.SetSiblingIndex(cards[cards.Count - 1].Button.transform.GetSiblingIndex() + 1);
                var c = CloneCard(template, go.transform);
                c.Class = d.Class;
                cards.Add(c);
            }
            if (cards.Count == origCount) return;
            Cards = cards.ToArray();
            LayoutCards(spanTop, spanBottom - 4f, origGap, last.sizeDelta.y);
            var hint = MobileUi.FindDeep(transform, "KeyHint");
            var ht = hint != null ? hint.GetComponent<TextMeshProUGUI>() : null;
            if (ht != null) ht.text = ht.text.Replace("1–" + origCount, "1–" + Cards.Length);
        }

        private Card CardOf(ChampionClass c)
        {
            foreach (var card in Cards) if (card != null && card.Class == c) return card;
            return null;
        }

        // Felder der Kopie über denselben relativen Pfad wie in der Vorlage finden
        private static Card CloneCard(Card t, Transform root)
        {
            Transform tr = t.Button.transform;
            return new Card
            {
                Button = root.GetComponent<Button>(),
                Frame = Same(t.Frame, tr, root),
                PortraitBg = Same(t.PortraitBg, tr, root),
                Portrait = Same(t.Portrait, tr, root),
                Initial = Same(t.Initial, tr, root),
                Name = Same(t.Name, tr, root),
                Tagline = Same(t.Tagline, tr, root),
                Accent = Same(t.Accent, tr, root),
                Lock = Same(t.Lock, tr, root),
            };
        }

        private static T Same<T>(T part, Transform templateRoot, Transform cloneRoot) where T : Component
        {
            if (part == null) return null;
            if (part.transform == templateRoot) return cloneRoot.GetComponent<T>();
            var path = new List<string>();
            for (var p = part.transform; p != null && p != templateRoot; p = p.parent) path.Insert(0, p.name);
            var found = cloneRoot.Find(string.Join("/", path));
            return found != null ? found.GetComponent<T>() : null;
        }

        // Karten gleichmäßig auf die bisherige Spalte verteilen (gleicher Abstand wie vorher), Inhalt mit der Höhe skalieren;
        // Tasten-Ziffer je Karte neu
        private void LayoutCards(float spanTop, float spanBottom, float gap, float origHeight)
        {
            int n = Cards.Length;
            float h = Mathf.Min(origHeight, (spanTop - spanBottom - gap * (n - 1)) / n);
            float k = h / Mathf.Max(1f, origHeight);
            for (int i = 0; i < n; i++)
            {
                var card = Cards[i];
                if (card == null || card.Button == null) continue;
                var rt = (RectTransform)card.Button.transform;
                rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, spanTop - i * (h + gap));
                if (Mathf.Approximately(k, 1f)) { SetCardKey(rt, i); continue; }
                if (_cardScaled.Contains(card)) { SetCardKey(rt, i); continue; }
                _cardScaled.Add(card);
                rt.sizeDelta = new Vector2(rt.sizeDelta.x, h);
                if (card.PortraitBg != null)
                {
                    var med = card.PortraitBg.rectTransform;
                    med.sizeDelta *= k;
                    med.anchoredPosition = new Vector2(med.anchoredPosition.x * (0.6f + 0.4f * k), med.anchoredPosition.y);
                }
                if (card.Lock != null) card.Lock.rectTransform.sizeDelta *= k;
                if (card.Initial != null) card.Initial.fontSize *= k;
                float shiftX = card.PortraitBg != null ? -card.PortraitBg.rectTransform.sizeDelta.x / k * (1f - k) : 0f;
                // Rahmen dünner zeichnen (9-Slice-Ränder ÷ Faktor), damit die Pergament-Innenfläche für Name und Tagline reicht
                if (card.Frame != null) card.Frame.pixelsPerUnitMultiplier /= k;
                if (card.Name != null)
                {
                    var nr = card.Name.rectTransform; // Pivot unten, knapp über der Kartenmitte
                    nr.anchoredPosition = new Vector2(nr.anchoredPosition.x + shiftX, -2f);
                    nr.sizeDelta = new Vector2(nr.sizeDelta.x - shiftX, h * 0.44f);
                    card.Name.fontSizeMax *= k * 0.92f;
                    card.Name.fontSizeMin = Mathf.Min(card.Name.fontSizeMin, card.Name.fontSizeMax) * 0.9f;
                    card.Name.fontSize = card.Name.fontSizeMax;
                }
                if (card.Tagline != null)
                {
                    var tr = card.Tagline.rectTransform; // Pivot oben, knapp unter der Kartenmitte
                    tr.anchoredPosition = new Vector2(tr.anchoredPosition.x + shiftX, -1f);
                    tr.sizeDelta = new Vector2(tr.sizeDelta.x - shiftX, h * 0.36f);
                    card.Tagline.fontSize *= k * 0.92f;
                    if (card.Tagline.enableAutoSizing) card.Tagline.fontSizeMax *= k * 0.92f;
                }
                var badge = rt.Find("KeyBadge") as RectTransform;
                if (badge != null)
                {
                    badge.sizeDelta *= Mathf.Lerp(1f, k, 0.5f);
                    badge.anchoredPosition *= k;
                }
                SetCardKey(rt, i);
            }
        }

        private readonly HashSet<Card> _cardScaled = new HashSet<Card>();

        private static void SetCardKey(RectTransform card, int index)
        {
            var key = card.Find("KeyBadge/Key");
            var t = key != null ? key.GetComponent<TextMeshProUGUI>() : null;
            if (t != null) t.text = (index + 1).ToString();
        }

        private int IndexOf(ChampionClass c)
        {
            for (int i = 0; i < Champions.Length; i++) if (Champions[i] != null && Champions[i].Class == c) return i;
            return 0;
        }

        private ChampionClass ClassAt(int i)
        {
            if (Champions.Length == 0) return ChampionClass.Mage;
            i = ((i % Champions.Length) + Champions.Length) % Champions.Length;
            return Champions[i] != null ? Champions[i].Class : ChampionClass.Mage;
        }

        private ChampionDefinitionSO Def(ChampionClass c)
        {
            foreach (var d in Champions) if (d != null && d.Class == c) return d;
            return null;
        }

        private void FillCards()
        {
            foreach (var card in Cards)
            {
                if (card == null) continue;
                var def = Def(card.Class);
                if (def == null) continue;
                if (card.Name != null) card.Name.text = def.DisplayName;
                if (card.Tagline != null) card.Tagline.text = def.Tagline;
                if (card.Accent != null) card.Accent.color = def.AccentColor;
                if (card.PortraitBg != null) card.PortraitBg.color = Color.Lerp(def.AccentColor, Color.white, 0.15f);
                bool hasPortrait = def.Portrait != null;
                if (card.Portrait != null)
                {
                    card.Portrait.gameObject.SetActive(hasPortrait);
                    if (hasPortrait) card.Portrait.sprite = def.Portrait;
                }
                if (card.Initial != null)
                {
                    card.Initial.gameObject.SetActive(!hasPortrait);
                    card.Initial.text = string.IsNullOrEmpty(def.DisplayName) ? "?" : def.DisplayName.Substring(0, 1);
                }
            }
        }

        // Champion wählen: Karte hervorheben, Details füllen, 3D-Vorschau fokussieren (Wahl wird erst mit "Spielen" gespeichert)
        public void Select(ChampionClass c, bool instant) => Select(c, instant, 0);

        // dir = Blätterrichtung für die Wechsel-Animation der Bühne (0 = kürzerer Weg)
        public void Select(ChampionClass c, bool instant, int dir)
        {
            _selected = c;
            var def = Def(c);

            foreach (var card in Cards)
            {
                if (card == null) continue;
                bool sel = card.Class == c;
                if (card.Frame != null && CardNormalSprite != null && CardSelectedSprite != null)
                    card.Frame.sprite = sel ? CardSelectedSprite : CardNormalSprite;
                if (card.Button != null) card.Button.transform.localScale = sel ? Vector3.one * 1.06f : Vector3.one;
            }

            if (def != null)
            {
                if (DetailName != null) DetailName.text = def.DisplayName;
                if (DetailTagline != null) DetailTagline.text = def.Tagline;
                if (DetailDescription != null) DetailDescription.text = MobileUi.TouchText(def.Description);
                if (DetailAccent != null) DetailAccent.color = def.AccentColor;
                FillAbilities(def);
            }

            if (Stage != null) Stage.Focus(c, instant, dir);
            RefreshLocks();

            // Lobby: Wahl sofort an den Server melden (gesperrte Champions sind nur ansehbar)
            if (_view == NetView.Lobby)
            {
                if (!IsLocked(c))
                {
                    GameSession.SelectedChampion = c;
                    var np = NetPlayer.Local;
                    if (np != null && np.ChampionClass != c) np.RequestChampion(c);
                    _champRequestTime = Time.unscaledTime;
                }
                RefreshLobby();
                return;
            }

            // Tastatur-Fokus auf "Spielen", damit Enter direkt startet
            if (Application.isPlaying && PlayButton != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(PlayButton.gameObject);
        }

        private void FillAbilities(ChampionDefinitionSO def)
        {
            foreach (var row in _rows)
            {
                if (row == null) continue;
                row.SetActive(false);
                if (Application.isPlaying) Destroy(row);
                else DestroyImmediate(row);
            }
            _rows.Clear();
            if (AbilityRowTemplate == null || AbilityContainer == null) return;

            foreach (var ab in def.Abilities)
            {
                if (ab == null) continue;
                var row = Instantiate(AbilityRowTemplate, AbilityContainer);
                row.name = "Ability_" + ab.Key;
                row.SetActive(true);
                _rows.Add(row);

                var icon = FindChild<Image>(row.transform, "Icon");
                if (icon != null)
                {
                    icon.enabled = ab.Icon != null;
                    icon.sprite = ab.Icon;
                }
                var key = FindChild<TextMeshProUGUI>(row.transform, "Key");
                // Asset-Kürzel („LMB“, „R“ …) = Standard-Taste des Slots → aktuelle Belegung anzeigen
                if (key != null)
                {
                    bool known = AbilitySlots.TryParseDefaultKey(ab.Key, out var slot);
                    key.text = !known ? ab.Key
                        : MobilePlatform.TouchMode ? KeyBindings.TouchShort(KeyBindings.OfSlot(slot)) : AbilitySlots.ShortKey(slot);
                    if (!key.enableAutoSizing)
                    {
                        key.fontSizeMax = key.fontSize;
                        key.fontSizeMin = 10f;
                        key.enableAutoSizing = true;
                    }
                }
                var title = FindChild<TextMeshProUGUI>(row.transform, "Name");
                if (title != null)
                {
                    string t = ab.Name;
                    if (ab.Element >= 0 && ab.Element < ElementNames.Length)
                        t += "  <size=70%><color=" + ElementColors[ab.Element] + ">" + ElementNames[ab.Element] +
                             " · per Schrein freischaltbar</color></size>";
                    title.text = t;
                }
                var desc = FindChild<TextMeshProUGUI>(row.transform, "Desc");
                if (desc != null) desc.text = MobileUi.TouchText(ab.Description); // Touch: „Zielpunkt“ statt „Mauszeiger“
            }
        }

        private static T FindChild<T>(Transform root, string name) where T : Component
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t.GetComponent<T>();
            return null;
        }

        // ---------------- Sperren ----------------

        // Rang der im Menü gewählten Stufe (Erfolge und Freischaltungen gelten pro Stufe)
        private static int MenuRank => Progression.Rank(GameSession.Difficulty);

        public static bool IsLocked(ChampionClass c) => !Progression.IsChampionUnlocked(c, false, MenuRank);

        // "Erreiche Welle 6 auf Schwer" (withRank = false: "Erreiche Welle 6" für die schmalen Karten)
        private static string LockGoal(ChampionClass c, bool withRank = true) =>
            Progression.GoalText(Progression.ChampionUnlock(c), MenuRank, withRank);

        // Kurzform für die Auswahl-Karte („Erreiche Welle 20“)
        public static string LockGoalShort(ChampionClass c) => LockGoal(c, false);

        private Color _nameColor = Color.white;

        private void CacheColors()
        {
            if (_colorsCached) return;
            _colorsCached = true;
            foreach (var card in Cards)
                if (card != null && card.Tagline != null) { _taglineColor = card.Tagline.color; break; }
            foreach (var card in Cards)
                if (card != null && card.Name != null) { _nameColor = card.Name.color; break; }
            if (DetailTagline != null) _detailTaglineColor = DetailTagline.color;
            if (PlayButton != null)
            {
                _playLabel = PlayButton.GetComponentInChildren<TextMeshProUGUI>(true);
                if (_playLabel != null) _playLabelText = _playLabel.text;
            }
        }

        // Karten, Detail-Panel, 3D-Bühne und "Spielen" an den Sperr-Stand anpassen
        private void RefreshLocks()
        {
            CacheColors();
            foreach (var card in Cards)
            {
                if (card == null) continue;
                var def = Def(card.Class);
                bool locked = IsLocked(card.Class);
                if (card.Lock != null) card.Lock.gameObject.SetActive(locked);
                // Gesperrt: ganze Karte ausgrauen (Rahmen, Name, Farbstreifen)
                if (card.Frame != null) card.Frame.color = locked ? LockedCardTint : Color.white;
                if (card.Name != null) card.Name.color = locked ? LockedNameColor : _nameColor;
                if (card.Initial != null) card.Initial.color = locked ? LockedNameColor : _nameColor;
                if (card.Accent != null && def != null)
                {
                    float ga = def.AccentColor.grayscale;
                    card.Accent.color = locked ? new Color(ga * 0.7f, ga * 0.7f, ga * 0.7f, def.AccentColor.a) : def.AccentColor;
                }
                if (card.Portrait != null) card.Portrait.color = locked ? LockedPortraitTint : Color.white;
                if (card.PortraitBg != null && def != null)
                {
                    Color bg = Color.Lerp(def.AccentColor, Color.white, 0.15f);
                    if (locked)
                    {
                        float g = bg.grayscale;
                        bg = Color.Lerp(bg, new Color(g, g, g), 0.75f) * 0.55f;
                        bg.a = 1f;
                    }
                    card.PortraitBg.color = bg;
                }
                if (card.Tagline != null && def != null)
                {
                    card.Tagline.text = locked ? "Gesperrt: " + LockGoal(card.Class, false) : def.Tagline;
                    card.Tagline.color = locked ? LockedTextColor : _taglineColor;
                }
                if (Stage != null) Stage.SetLocked(card.Class, locked);
            }

            bool selLocked = IsLocked(_selected);
            var sdef = Def(_selected);
            string onRank = " auf " + Progression.RankName(MenuRank);
            if (DetailTagline != null && sdef != null)
            {
                DetailTagline.text = selLocked ? "Gesperrt" + onRank + " – " + LockGoal(_selected) : sdef.Tagline;
                DetailTagline.color = selLocked ? LockedTextColor : _detailTaglineColor;
            }
            // Gesperrte Map blockiert "Spielen" ebenso (Hinweis: Champion-Sperre zuerst). In der Lobby zeigt die Kachel die
            // Map des Hosts – sie darf für Clients gesperrt sein (der Host hat sie freigeschaltet), also keine Sperre.
            var map = SelectedMap;
            bool mapLocked = _view != NetView.Lobby && IsMapLocked(map);
            bool blocked = selLocked || mapLocked;
            if (PlayButton != null)
            {
                PlayButton.interactable = !blocked;
                if (PlayButton.image != null) PlayButton.image.color = blocked ? LockedPlayTint : Color.white;
            }
            if (_playLabel != null) _playLabel.text = blocked ? "Gesperrt" : _playLabelText;
            if (PlayLockHint != null)
            {
                PlayLockHint.gameObject.SetActive(blocked);
                if (selLocked)
                    PlayLockHint.text = (sdef != null ? sdef.DisplayName : _selected.ToString()) + onRank + " gesperrt – " + LockGoal(_selected);
                else if (mapLocked)
                    PlayLockHint.text = map.DisplayName + " gesperrt – " + Progression.MapGoalText(map);
            }
            // Sperr-Hinweis und Stufen-Beschreibung teilen sich die Zeile über "Spielen"
            if (DifficultyDescription != null) DifficultyDescription.gameObject.SetActive(!(blocked && PlayLockHint != null));
            RefreshMaps();
            if (_carousel != null) _carousel.Refresh();
        }

        // ---------------- Map (Walddorf, Paket C-Menü) ----------------

        private class MapTile
        {
            public MapDefinitionSO Map;
            public Button Button;
            public RawImage Thumb;
            public Image Lock, Band, SelectFrame;
            public TextMeshProUGUI Name, Sub;
        }

        private readonly List<MapTile> _mapTiles = new List<MapTile>();
        private MapDefinitionSO _selectedMap;

        // Im Menü gewählte bzw. angezeigte Map (in der Lobby beim Client: die Map des Hosts); nie null
        public MapDefinitionSO SelectedMap => _selectedMap != null ? _selectedMap : MapRegistry.Default;

        public static bool IsMapLocked(MapDefinitionSO m) => m != null && !Progression.IsMapUnlocked(m);

        // Eigene, spielbare Map: gespeicherte Wahl, gesperrt (z. B. nach dem Zurücksetzen der Erfolge) → Standard (Stadt)
        private static MapDefinitionSO OwnMap()
        {
            var m = GameSession.Map;
            return IsMapLocked(m) ? MapRegistry.Default : m;
        }

        private void InitMaps()
        {
            _selectedMap = OwnMap();
            // Gespeicherte Map gesperrt → Stadt auch speichern (Lobby/Spielstart lesen GameSession.MapId)
            if (PlayerPrefs.HasKey("map") && GameSession.MapId != _selectedMap.Id) GameSession.MapId = _selectedMap.Id;
            BuildMapTiles();
            RefreshMaps();
        }

        // Kacheln aus MapRegistry.All (Reihenfolge Order) in der Zeile MapSelect verteilen. Fehlt Map_Forest, gibt es
        // eben nur die Stadt-Kachel über die ganze Breite.
        private void BuildMapTiles()
        {
            foreach (var t in _mapTiles)
            {
                if (t == null || t.Button == null) continue;
                if (Application.isPlaying) Destroy(t.Button.gameObject);
                else DestroyImmediate(t.Button.gameObject);
            }
            _mapTiles.Clear();
            if (MapSelect == null || MapTileTemplate == null) return;
            MapTileTemplate.SetActive(false);
            // Reste früherer Aufbauten (z. B. Init im Edit-Mode) entfernen – nur die Vorlage bleibt
            for (int i = MapSelect.childCount - 1; i >= 0; i--)
            {
                var c = MapSelect.GetChild(i).gameObject;
                if (c == MapTileTemplate) continue;
                if (Application.isPlaying) { c.SetActive(false); Destroy(c); }
                else DestroyImmediate(c);
            }

            var maps = MapRegistry.All;
            int n = maps.Count > 0 ? maps.Count : 1;
            float totalW = MapSelect.rect.width > 1f ? MapSelect.rect.width : MapSelect.sizeDelta.x;
            float h = MapSelect.rect.height > 1f ? MapSelect.rect.height : MapSelect.sizeDelta.y;
            float w = (totalW - MapTileGap * (n - 1)) / n;
            for (int i = 0; i < n; i++)
            {
                var m = maps.Count > 0 ? maps[i] : MapRegistry.Default;
                var go = Instantiate(MapTileTemplate, MapSelect);
                go.name = "Map_" + m.Id;
                go.SetActive(true);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
                rt.pivot = new Vector2(0f, 0f);
                rt.anchoredPosition = new Vector2(i * (w + MapTileGap), 0f);
                rt.sizeDelta = new Vector2(w, h);
                var tile = new MapTile
                {
                    Map = m,
                    Button = go.GetComponent<Button>(),
                    Thumb = FindChild<RawImage>(go.transform, "Thumb"),
                    Lock = FindChild<Image>(go.transform, "Lock"),
                    Band = FindChild<Image>(go.transform, "Caption"),
                    SelectFrame = FindChild<Image>(go.transform, "SelectFrame"),
                    Name = FindChild<TextMeshProUGUI>(go.transform, "Name"),
                    Sub = FindChild<TextMeshProUGUI>(go.transform, "Sub"),
                };
                if (tile.Button != null)
                {
                    int idx = i;
                    tile.Button.onClick.RemoveAllListeners();
                    tile.Button.onClick.AddListener(() => SelectMap(idx));
                }
                _mapTiles.Add(tile);
            }
        }

        // Vorschaubild: MapDefinitionSO.Preview, sonst Ersatzbild per Id, sonst Platzhalter
        public Sprite PreviewFor(MapDefinitionSO m)
        {
            if (m == null) return MapPreviewPlaceholder;
            if (m.Preview != null) return m.Preview;
            foreach (var e in MapPreviews)
                if (e != null && e.Sprite != null && e.Id == m.Id) return e.Sprite;
            return MapPreviewPlaceholder;
        }

        private int MapIndex()
        {
            var maps = MapRegistry.All;
            for (int i = 0; i < maps.Count; i++) if (maps[i] == SelectedMap) return i;
            return 0;
        }

        // Tastatur/Gamepad: zyklisch weiter (zwei Maps = umschalten)
        private void CycleMap(int delta)
        {
            int n = MapRegistry.All.Count;
            if (n <= 1) return;
            SelectMap(((MapIndex() + delta) % n + n) % n);
        }

        // Map wählen. Gesperrte Maps sind im Hauptbildschirm ansehbar (Schloss, "Spielen" gesperrt), gespeichert wird nur
        // eine freigeschaltete Wahl (GameSession.MapId). In der Lobby wählt nur der Host, und nur eine Map, die er selbst
        // freigeschaltet hat; sie reist mit der Schwierigkeit an die Clients (NetLobby/LobbyCodec).
        public void SelectMap(int index)
        {
            var maps = MapRegistry.All;
            if (maps.Count == 0 || _loading) return;
            if (_view == NetView.Join) return;
            if (_view == NetView.Lobby && Net.IsClientOnly) return;
            index = Mathf.Clamp(index, 0, maps.Count - 1);
            var m = maps[index];
            if (m == null) return;
            bool locked = IsMapLocked(m);
            if (_view == NetView.Lobby && locked)
            {
                ShowNetMessage(m.DisplayName + " ist gesperrt – " + Progression.MapGoalText(m), 4f);
                return;
            }
            bool changed = m != _selectedMap;
            _selectedMap = m;
            if (!locked && GameSession.MapId != m.Id) GameSession.MapId = m.Id;
            if (changed && Application.isPlaying) GameAudio.Play(SfxId.UiClick);
            RefreshLocks();
            if (MainMenuMeta.Instance != null) MainMenuMeta.Instance.Refresh(); // Belagerungsstufe/Rekord der Map
            if (_view == NetView.Lobby)
            {
                NetLobby.PushDifficulty(GameSession.DifficultyId);
                RefreshLobby();
                return;
            }
            if (Application.isPlaying && PlayButton != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(PlayButton.gameObject);
        }

        // Kacheln: gewählte Map Holz + Cremeschrift (wie die Schwierigkeit), andere Pergament; gesperrt: Schloss, graues Bild
        private void RefreshMaps()
        {
            if (_mapTiles.Count == 0) return;
            bool inLobby = _view == NetView.Lobby;
            bool canChoose = !inLobby || !Net.IsClientOnly;
            foreach (var t in _mapTiles)
            {
                if (t == null || t.Map == null) continue;
                bool sel = t.Map == SelectedMap;
                bool locked = IsMapLocked(t.Map);
                bool showLock = locked && !(inLobby && sel); // Host-Map beim Client nicht als gesperrt zeigen
                if (t.Button != null)
                {
                    t.Button.interactable = canChoose && !(inLobby && locked);
                    var img = t.Button.image;
                    if (img != null)
                    {
                        var spr = sel ? DifficultySelectedSprite : DifficultyNormalSprite;
                        if (spr != null) img.sprite = spr;
                        img.color = showLock && !sel ? LockedCardTint : Color.white;
                    }
                    var ss = t.Button.spriteState;
                    var hover = sel ? DifficultySelectedHoverSprite : DifficultyNormalHoverSprite;
                    if (hover != null)
                    {
                        ss.highlightedSprite = hover;
                        ss.selectedSprite = hover;
                        ss.pressedSprite = hover;
                        t.Button.spriteState = ss;
                    }
                }
                if (t.Thumb != null)
                {
                    var spr = PreviewFor(t.Map);
                    SetThumb(t.Thumb, spr);
                    t.Thumb.color = showLock ? MapLockedThumbTint : (sel ? Color.white : MapUnselectedThumbTint);
                }
                if (t.Lock != null) t.Lock.gameObject.SetActive(showLock);
                // Gewählt: Goldrahmen (wie die gewählte Champion-Karte) + Holzleiste unter dem Namen (wie die Schwierigkeit);
                // sonst dunkles, halbtransparentes Band
                if (t.SelectFrame != null) t.SelectFrame.gameObject.SetActive(sel);
                if (t.Band != null)
                {
                    t.Band.sprite = sel ? DifficultySelectedSprite : null;
                    t.Band.color = sel ? (showLock ? LockedCardTint : Color.white) : MapBandColor;
                }
                if (t.Name != null)
                {
                    t.Name.text = t.Map.DisplayName;
                    Color nc = MapNameColor;
                    if (showLock) nc = Color.Lerp(MapNameColor, Color.gray, 0.45f);
                    else if (!sel) nc.a = 0.9f;
                    t.Name.color = nc;
                }
                if (t.Sub != null)
                {
                    t.Sub.text = showLock
                        ? (t.Map.UnlockAchievementId == "dawn" ? "Gesperrt: Morgengrauen" : "Gesperrt")
                        : ShortTagline(t.Map.Tagline);
                    t.Sub.color = showLock ? MapLockedSubColor : MapSubColor;
                }
            }
        }

        // Kachel-Unterzeile: nur der erste Teil der Tagline (vor " – "), damit sie einzeilig in gut lesbarer Größe passt
        // ("Ein Dorf mitten im Wald – Goblins, …" → "Ein Dorf mitten im Wald"); die volle Tagline bleibt im Asset.
        public static string ShortTagline(string tagline)
        {
            if (string.IsNullOrEmpty(tagline)) return "";
            string s = tagline.Replace('\n', ' ').Trim();
            foreach (var sep in new[] { " – ", " — ", " - ", ": " })
            {
                int i = s.IndexOf(sep, System.StringComparison.Ordinal);
                if (i > 0) return s.Substring(0, i).Trim();
            }
            return s;
        }

        // Vorschaubild füllt die Kachel: RawImage mit der Sprite-Textur, mittig auf das Seitenverhältnis der Kachel
        // zugeschnitten (kein Verzerren, keine Ränder)
        private static void SetThumb(RawImage img, Sprite spr)
        {
            img.enabled = spr != null && spr.texture != null;
            if (!img.enabled) return;
            var tex = spr.texture;
            img.texture = tex;
            Rect r = spr.textureRect;
            Rect box = img.rectTransform.rect;
            float target = box.height > 1f ? box.width / box.height : 16f / 9f;
            float src = r.height > 0f ? r.width / r.height : target;
            if (target > src) { float h = r.width / target; r.y += (r.height - h) * 0.5f; r.height = h; }
            else { float w = r.height * target; r.x += (r.width - w) * 0.5f; r.width = w; }
            img.uvRect = new Rect(r.x / tex.width, r.y / tex.height, r.width / tex.width, r.height / tex.height);
        }

        // Gamepad (wie Tastatur Q/E bzw. M): Schultertasten = Schwierigkeit, Trigger = Map; nur Hauptbildschirm/Lobby ohne Overlays
        private void HandleGamepad()
        {
            var gp = Gamepad.current;
            if (gp == null || _view == NetView.Join) return;
            if (KeyBindingsMenu.IsOpen || MainMenuMeta.IsCodexOpen || RunHistoryMenu.IsOpen) return;
            if (SettingsPanel != null && SettingsPanel.activeSelf) return;
            if (AchievementsPanel != null && AchievementsPanel.activeSelf) return;
            // Steuerkreuz links/rechts: Champion wechseln (auch als Lobby-Gast; Hoch/Runter bleibt der Knopf-Navigation)
            if (gp.dpad.left.wasPressedThisFrame) { Step(-1); return; }
            if (gp.dpad.right.wasPressedThisFrame) { Step(1); return; }
            if (_view == NetView.Lobby && Net.IsClientOnly) return;
            if (gp.leftShoulder.wasPressedThisFrame) SelectDifficulty(DifficultyIndex() - 1);
            else if (gp.rightShoulder.wasPressedThisFrame) SelectDifficulty(DifficultyIndex() + 1);
            else if (gp.leftTrigger.wasPressedThisFrame) CycleMap(-1);
            else if (gp.rightTrigger.wasPressedThisFrame) CycleMap(1);
        }

        // ---------------- Schwierigkeit ----------------

        // Index der gespeicherten Stufe in DifficultySO.All (unbekannt → Normal)
        private static int DifficultyIndex()
        {
            var all = DifficultySO.All;
            var cur = GameSession.Difficulty;
            for (int i = 0; i < all.Count; i++) if (all[i] == cur) return i;
            return 0;
        }

        // Stufe wählen und sofort speichern (gilt für das nächste Spiel); Sperren und Erfolge-Seite folgen der Stufe
        public void SelectDifficulty(int index)
        {
            var all = DifficultySO.All;
            if (all.Count == 0) return;
            // In der Lobby bestimmt der Host die Stufe
            if (_view == NetView.Lobby && Net.IsClientOnly) return;
            index = Mathf.Clamp(index, 0, all.Count - 1);
            if (all[index] == null) return;
            GameSession.Difficulty = all[index];
            RefreshDifficulty();
            RefreshLocks();
            if (_view == NetView.Lobby)
            {
                NetLobby.PushDifficulty(GameSession.DifficultyId);
                EnsureUnlockedChampion();
                RefreshLobby();
                return;
            }
            if (AchievementsPanel != null && AchievementsPanel.activeSelf)
            {
                FillAchievements();
                return; // Fokus bleibt auf der Erfolge-Seite
            }
            // Fokus zurück auf "Spielen", damit Enter weiter direkt startet
            if (Application.isPlaying && PlayButton != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(PlayButton.gameObject);
        }

        // Knöpfe beschriften, gewählte Stufe hervorheben (Holz statt Pergament), Beschreibung füllen
        private void RefreshDifficulty()
        {
            var all = DifficultySO.All;
            var cur = GameSession.Difficulty;
            for (int i = 0; i < DifficultyButtons.Length; i++)
            {
                var btn = DifficultyButtons[i];
                if (btn == null) continue;
                var d = i < all.Count ? all[i] : null;
                btn.gameObject.SetActive(d != null);
                if (d == null) continue;
                bool sel = d == cur;
                if (btn.image != null)
                {
                    var spr = sel ? DifficultySelectedSprite : DifficultyNormalSprite;
                    if (spr != null) btn.image.sprite = spr;
                }
                var ss = btn.spriteState;
                var hover = sel ? DifficultySelectedHoverSprite : DifficultyNormalHoverSprite;
                if (hover != null)
                {
                    ss.highlightedSprite = hover;
                    ss.selectedSprite = hover;
                    ss.pressedSprite = hover;
                    btn.spriteState = ss;
                }
                var label = btn.GetComponentInChildren<TextMeshProUGUI>(true);
                if (label != null)
                {
                    label.text = d.DisplayName;
                    label.color = sel ? DifficultySelectedTextColor : DifficultyNormalTextColor;
                }
            }
            if (DifficultyDescription != null)
                DifficultyDescription.text = "<b>" + cur.DisplayName + "</b> – " + cur.EffectSummary();
            if (MainMenuMeta.Instance != null) MainMenuMeta.Instance.Refresh(); // Ziel hängt an der Stufe
        }

        // ---------------- Erfolge ----------------

        public void ShowAchievements(bool show)
        {
            if (AchievementsPanel != null) AchievementsPanel.SetActive(show);
            if (show)
            {
                FillAchievements();
                if (AchievementsScroll != null) AchievementsScroll.verticalNormalizedPosition = 1f;
            }
            if (!Application.isPlaying || EventSystem.current == null) return;
            if (show && AchievementsBackButton != null) EventSystem.current.SetSelectedGameObject(AchievementsBackButton.gameObject);
            else if (!show && AchievementsButton != null && AchievementsPanel != null) EventSystem.current.SetSelectedGameObject(null);
        }

        // Liste neu aufbauen (Reihenfolge wie in der Datenbank)
        public void FillAchievements()
        {
            foreach (var row in _achievementRows)
            {
                if (row == null) continue;
                row.SetActive(false);
                if (Application.isPlaying) Destroy(row);
                else DestroyImmediate(row);
            }
            _achievementRows.Clear();

            var all = Progression.All;
            int rank = MenuRank;
            if (AchievementsTitle == null && AchievementsPanel != null)
            {
                var ribbon = FindChild<RectTransform>(AchievementsPanel.transform, "Ribbon");
                if (ribbon != null) AchievementsTitle = FindChild<TextMeshProUGUI>(ribbon, "Title");
            }
            if (AchievementsTitle != null) AchievementsTitle.text = "Erfolge – " + Progression.RankName(rank);
            if (AchievementsCounter != null) AchievementsCounter.text = $"{Progression.AchievedCountFor(rank)} / {all.Count}";
            if (AchievementRowTemplate == null || AchievementsContent == null) return;

            var db = AchievementDatabaseSO.Instance;
            // Abschnitte: Allgemein (ohne Champion), dann je Champion (Skin-Erfolge); innerhalb Reihenfolge der Datenbank
            for (int section = -1; section < GameSession.ChampionCount; section++)
            {
                bool headerDone = false;
                foreach (var a in all)
                {
                    if (a == null || (a.Champion < 0 ? -1 : a.Champion) != section) continue;
                    if (!headerDone)
                    {
                        headerDone = true;
                        AddAchievementHeader(section < 0 ? "Allgemein" : AchievementDatabaseSO.ChampionName(section));
                    }
                    var row = Instantiate(AchievementRowTemplate, AchievementsContent);
                    row.name = "Achievement_" + a.Id;
                    row.SetActive(true);
                    _achievementRows.Add(row);
                    FillAchievementRow(row, a, db, rank);
                }
            }
            if (Application.isPlaying) Canvas.ForceUpdateCanvases();
        }

        // Abschnitts-Überschrift der Erfolge-Liste (zur Laufzeit, Schrift wie der Titel einer Zeile)
        private void AddAchievementHeader(string text)
        {
            var go = new GameObject("Section_" + text, typeof(RectTransform));
            go.transform.SetParent(AchievementsContent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            var src = AchievementRowTemplate != null ? FindChild<TextMeshProUGUI>(AchievementRowTemplate.transform, "Title") : null;
            if (src != null)
            {
                tmp.font = src.font;
                tmp.color = src.color;
                tmp.fontSize = src.fontSize * 1.25f;
            }
            else tmp.fontSize = 40f;
            tmp.text = text;
            tmp.alignment = TextAlignmentOptions.BottomLeft;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.raycastTarget = false;
            tmp.margin = new Vector4(12f, 0f, 0f, 4f);
            var le = go.AddComponent<LayoutElement>();
            le.preferredHeight = Mathf.Max(56f, tmp.fontSize * 1.5f);
            le.minHeight = le.preferredHeight;
            _achievementRows.Add(go);
        }

        // Zeile für die Stufe rank: Status/Fortschritt der Stufe, Marker L/N/S für alle Stufen
        private void FillAchievementRow(GameObject row, AchievementDefinition a, AchievementDatabaseSO db, int rank)
        {
            bool done = Progression.IsAchieved(a, rank);
            var t = row.transform;

            var bg = row.GetComponent<Image>();
            if (bg != null)
            {
                if (CardNormalSprite != null && CardSelectedSprite != null) bg.sprite = done ? CardSelectedSprite : CardNormalSprite;
                bg.color = done ? AchievedRowColor : OpenRowColor;
            }

            var icon = FindChild<Image>(t, "MedalIcon");
            if (icon != null)
            {
                var ms = AchievementDatabaseSO.DisplayIcon(a); // ohne eigenes Icon: Icon des Belohnungs-Skins
                icon.sprite = ms;
                icon.enabled = ms != null;
                icon.color = done ? Color.white : LockedIconTint;
            }
            var frame = FindChild<Image>(t, "MedalFrame");
            if (frame != null && db != null)
            {
                Sprite f = done ? db.MedalFrame : (db.MedalFrameLocked != null ? db.MedalFrameLocked : db.MedalFrame);
                if (f != null) frame.sprite = f;
            }

            var title = FindChild<TextMeshProUGUI>(t, "Title");
            if (title != null)
            {
                title.text = a.Title;
            }
            var desc = FindChild<TextMeshProUGUI>(t, "Desc");
            if (desc != null) desc.text = AchievementDatabaseSO.GetConditionText(a);

            int cur, target;
            Progression.GetProgress(a, out cur, out target, rank);
            var fill = FindChild<Image>(t, "BarFill");
            if (fill != null)
            {
                var frt = fill.rectTransform;
                frt.anchorMax = new Vector2(Mathf.Clamp01(target > 0 ? cur / (float)target : 0f), frt.anchorMax.y);
                fill.color = done ? AchievedBarColor : OpenBarColor;
                fill.enabled = cur > 0;
            }
            var progress = FindChild<TextMeshProUGUI>(t, "Progress");
            if (progress != null)
                progress.text = done ? "<color=#3E7A26>Erreicht</color>" : cur.ToString(Inv) + " / " + target.ToString(Inv);

            FillTierMarkers(t, Progression.AchievedRank(a));

            // Belohnung
            var label = FindChild<TextMeshProUGUI>(t, "RewardLabel");
            var name = FindChild<TextMeshProUGUI>(t, "RewardName");
            var rIcon = FindChild<Image>(t, "RewardIcon");
            Sprite rs;
            string rLabel, rName;
            string skin = ShopCatalogSO.RewardName(a.Id);
            if (skin.Length > 0)
            {
                // Skin-Erfolg: Belohnung = Shop-Item(s), z. B. "Goldener Stab + Goldene Robe"
                rs = ShopCatalogSO.RewardIcon(a.Id);
                rLabel = "Belohnung (Skin)";
                rName = skin;
            }
            else if (a.IsTrophy)
            {
                rs = db != null ? db.TrophyIcon : null;
                rLabel = "Belohnung";
                rName = "Trophäe";
            }
            else
            {
                rs = db != null ? db.GetUnlockIcon(a.Unlock) : null;
                rName = Progression.GetUnlockName(a.Unlock);
                rLabel = "Schaltet frei:";
                if (db != null)
                {
                    // Gemeinsame Freischaltung (z. B. Super-Elementare): Partner-Erfolge nennen
                    var others = new List<string>();
                    foreach (var r in db.GetRequirements(a.Unlock, _reqBuffer))
                        if (r != a) others.Add("„" + r.Title + "“");
                    if (others.Count > 0) rLabel = "Schaltet frei (mit " + string.Join(", ", others.ToArray()) + "):";
                }
            }
            if (label != null) label.text = rLabel;
            if (name != null) name.text = rName;
            if (rIcon != null)
            {
                rIcon.sprite = rs;
                rIcon.enabled = rs != null;
                rIcon.color = done ? Color.white : new Color(0.8f, 0.8f, 0.8f, 1f);
            }
        }

        // Marker Tier1..3 (Leicht/Normal/Schwer): erreicht, wenn der Erfolg auf dieser Stufe oder höher geschafft wurde
        private void FillTierMarkers(Transform row, int achievedRank)
        {
            var tiers = FindChild<RectTransform>(row, "Tiers");
            if (tiers == null) return;
            for (int r = Progression.RankEasy; r <= Progression.MaxRank; r++)
            {
                var marker = tiers.Find("Tier" + r);
                if (marker == null) continue;
                bool on = achievedRank >= r;
                var img = marker.GetComponent<Image>();
                if (img != null) img.color = on ? TierAchievedColor : TierOpenColor;
                var lbl = marker.GetComponentInChildren<TextMeshProUGUI>(true);
                if (lbl != null)
                {
                    string name = Progression.RankName(r);
                    lbl.text = name.Length > 0 ? name.Substring(0, 1) : r.ToString(Inv);
                    lbl.color = on ? TierAchievedTextColor : TierOpenTextColor;
                }
            }
        }

        // ---------------- Buttons ----------------

        // Einzelspieler: lokaler Host ohne Mitspieler, der Host lädt die Spielszene per NGO-SceneManager
        public void Play()
        {
            if (_loading || _view != NetView.Main || IsLocked(_selected) || IsMapLocked(SelectedMap)) return;
            GameSession.SelectedChampion = _selected;
            if (GameSession.MapId != SelectedMap.Id) GameSession.MapId = SelectedMap.Id;
            if (!Application.isPlaying) return;
            _loading = true;
            StartCoroutine(LoadGame());
        }

        private IEnumerator FadeOut()
        {
            if (Fader == null) yield break;
            Fader.blocksRaycasts = true;
            for (float t = 0f; t < FadeTime; t += Time.unscaledDeltaTime)
            {
                Fader.alpha = t / FadeTime;
                yield return null;
            }
            Fader.alpha = 1f;
        }

        private void ResetFader()
        {
            if (Fader == null) return;
            Fader.alpha = 0f;
            Fader.blocksRaycasts = false;
        }

        private IEnumerator LoadGame()
        {
            yield return FadeOut();

            if (Application.CanStreamedLevelBeLoaded(GameSession.GameScene))
            {
                var ns = NetSession.Instance;
                // Reste einer alten Verbindung beenden
                if (Net.IsRunning)
                {
                    var t = ns.ShutdownAsync();
                    while (!t.IsCompleted) yield return null;
                }
                if (ns.StartSolo()) ns.StartGame();
                else SceneManager.LoadScene(GameSession.GameScene); // NetBootstrap startet dann selbst einen Solo-Host
            }
            else
            {
#if UNITY_EDITOR
                // Szene nicht in den Build Settings: im Editor trotzdem starten (NetBootstrap startet den Solo-Host)
                if (System.IO.File.Exists(GameSession.Map.ScenePath))
                {
                    UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                        GameSession.Map.ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
                    yield break;
                }
#endif
                // Szene fehlt (z. B. Walddorf noch nicht gebaut): Meldung statt Absturz, Menü bleibt bedienbar
                Debug.LogError("MainMenuUI: Spielszene '" + GameSession.GameScene + "' (" + GameSession.Map.ScenePath + ") fehlt in den Build Settings.");
                ShowNetMessage(MapMissingText(GameSession.Map));
                _loading = false;
                ResetFader();
            }
        }

        // ---------------- Mehrspieler: Hosten / Beitreten / Lobby ----------------

        private enum NetView { Main, Join, Lobby }

        private NetView _view = NetView.Main;
        // Hauptbildschirm (nicht Lobby/Beitreten) – für MainMenuMeta
        public bool IsMainView => _view == NetView.Main;
        private bool _connecting;      // Hosten/Beitreten läuft (async)
        private bool _leaving;
        private bool _netInitialized;
        private float _lobbyTime;
        private float _champRequestTime = -10f;
        private float _lobbyRefreshTimer;
        private float _messageTimer;
        private float _copyFeedbackTimer;
        private string _lastStatus;
        private string _copyLabelText;
        private TextMeshProUGUI _copyLabel, _readyLabel, _startLabel;

        private void InitNetwork()
        {
            if (!Application.isPlaying || _netInitialized) return;
            _netInitialized = true;

            if (HostButton != null) HostButton.onClick.AddListener(HostOnline);
            if (JoinButton != null) JoinButton.onClick.AddListener(() => SetView(NetView.Join));
            if (JoinConfirmButton != null) JoinConfirmButton.onClick.AddListener(ConfirmJoin);
            if (JoinBackButton != null) JoinBackButton.onClick.AddListener(() => { if (!_connecting) SetView(NetView.Main); });
            if (LanHostButton != null) LanHostButton.onClick.AddListener(HostLan);
            if (JoinCodeInput != null)
            {
                JoinCodeInput.characterLimit = 32;
                JoinCodeInput.onValidateInput += (text, index, ch) => char.IsWhiteSpace(ch) ? '\0' : char.ToUpperInvariant(ch);
                JoinCodeInput.onSubmit.AddListener(_ => ConfirmJoin());
            }
            if (CopyCodeButton != null)
            {
                CopyCodeButton.onClick.AddListener(CopyCode);
                _copyLabel = CopyCodeButton.GetComponentInChildren<TextMeshProUGUI>(true);
                if (_copyLabel != null) _copyLabelText = _copyLabel.text;
            }
            if (ReadyButton != null)
            {
                ReadyButton.onClick.AddListener(ToggleReady);
                _readyLabel = ReadyButton.GetComponentInChildren<TextMeshProUGUI>(true);
            }
            if (StartButton != null)
            {
                StartButton.onClick.AddListener(StartLobbyGame);
                _startLabel = StartButton.GetComponentInChildren<TextMeshProUGUI>(true);
            }
            if (LeaveButton != null) LeaveButton.onClick.AddListener(LeaveLobby);
            if (LobbyNameInput != null)
            {
                LobbyNameInput.characterLimit = 20;
                LobbyNameInput.onEndEdit.AddListener(SubmitName);
            }

            var ns = NetSession.Instance;
            ns.OnStatus += HandleNetStatus;
            ns.OnDisconnected += HandleNetDisconnected;
            NetPlayer.OnLobbyChanged += RefreshLobby;
            NetLobby.OnDifficultyChanged += HandleRoomDifficultyChanged;

            // Zurück im Menü ohne Verbindung: eigene Schwierigkeit des Clients wiederherstellen
            if (!Net.IsRunning)
            {
                NetLobby.RestoreLocalDifficulty();
                RefreshDifficulty();
                RefreshLocks();
            }

            // Grund der letzten Trennung als Hinweis
            if (!string.IsNullOrEmpty(NetSession.LastDisconnectReason))
            {
                ShowNetMessage(NetSession.LastDisconnectReason);
                NetSession.LastDisconnectReason = null;
            }

            // Kommandozeile (Testautomatisierung) oder noch laufende Verbindung → Lobby
            bool started = NetSession.HandleCommandLine();
            if (started)
            {
                // -netmap kann die Map nach InitMaps geändert haben → Kacheln/Lobby nachziehen
                _selectedMap = OwnMap();
                RefreshMaps();
                SetView(NetView.Lobby);
            }
            else if (Net.IsRunning)
            {
                if (ns.Mode == NetMode.Solo || ns.Mode == NetMode.None) _ = ns.ShutdownAsync();
                else SetView(NetView.Lobby);
            }
            else SetView(NetView.Main);
        }

        void OnDestroy()
        {
            if (!_netInitialized) return;
            if (NetSession.Exists)
            {
                NetSession.Instance.OnStatus -= HandleNetStatus;
                NetSession.Instance.OnDisconnected -= HandleNetDisconnected;
            }
            NetPlayer.OnLobbyChanged -= RefreshLobby;
            NetLobby.OnDifficultyChanged -= HandleRoomDifficultyChanged;
        }

        private void SetView(NetView view)
        {
            var prevView = _view;
            _view = view;
            bool main = view == NetView.Main;
            bool lobby = view == NetView.Lobby;

            SetActive(PlayButton, main);
            SetActive(HostButton, main);
            SetActive(JoinButton, main);
            SetActive(SettingsButton, main);
            SetActive(AchievementsButton, main);
            SetActive(QuitButton, main);
            if (JoinPanel != null) JoinPanel.SetActive(view == NetView.Join);
            if (LobbyPanel != null) LobbyPanel.SetActive(lobby);
            if (DetailPanel != null) DetailPanel.SetActive(!lobby || LobbyPanel == null);
            if (!main)
            {
                ShowSettings(false);
                ShowAchievements(false);
            }

            if (view == NetView.Join)
            {
                if (JoinStatus != null) JoinStatus.text = "Gib den Raumcode deines Mitspielers ein.";
                SetJoinInteractable(true);
                if (JoinCodeInput != null)
                {
                    JoinCodeInput.text = "";
                    JoinCodeInput.ActivateInputField();
                    if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(JoinCodeInput.gameObject);
                }
            }
            else if (lobby)
            {
                _lobbyTime = 0f;
                if (LobbyNameInput != null) LobbyNameInput.SetTextWithoutNotify(NetPlayer.LocalPlayerName);
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
                RefreshDifficulty();
                RefreshLocks();
                RefreshLobby();
            }
            else
            {
                _connecting = false;
                // Schwierigkeit eines verlassenen Raums nicht übernehmen
                if (!Net.IsRunning)
                {
                    NetLobby.RestoreLocalDifficulty();
                    RefreshDifficulty();
                }
                SetDifficultyInteractable(true);
                // Map eines verlassenen Raums (Client) nicht übernehmen: eigene Wahl wieder anzeigen
                if (prevView == NetView.Lobby || _selectedMap == null || !IsMapLocked(_selectedMap))
                    _selectedMap = OwnMap();
                RefreshLocks();
                if (MainMenuMeta.Instance != null) MainMenuMeta.Instance.Refresh();
                if (EventSystem.current != null && PlayButton != null) EventSystem.current.SetSelectedGameObject(PlayButton.gameObject);
            }
        }

        private static void SetActive(Component c, bool on)
        {
            if (c != null && c.gameObject.activeSelf != on) c.gameObject.SetActive(on);
        }

        private void SetDifficultyInteractable(bool on)
        {
            foreach (var b in DifficultyButtons)
                if (b != null) b.interactable = on;
        }

        private void SetJoinInteractable(bool on)
        {
            if (JoinConfirmButton != null) JoinConfirmButton.interactable = on;
            if (JoinBackButton != null) JoinBackButton.interactable = on;
            if (LanHostButton != null) LanHostButton.interactable = on;
            if (JoinCodeInput != null) JoinCodeInput.interactable = on;
        }

        // Champion für die Verbindung festlegen (NetPlayer meldet ihn beim Spawn); gesperrt → erster freier.
        // Gleiches für die Map: eine nur angesehene, gesperrte Map wird nicht gehostet.
        private void PrepareConnect()
        {
            ChampionClass c = _selected;
            if (IsLocked(c)) c = FirstUnlocked();
            GameSession.SelectedChampion = c;
            if (IsMapLocked(SelectedMap)) _selectedMap = OwnMap();
            if (GameSession.MapId != SelectedMap.Id) GameSession.MapId = SelectedMap.Id;
            ShowNetMessage(null);
        }

        private static string MapMissingText(MapDefinitionSO m) =>
            "Die Karte „" + (m != null ? m.DisplayName : "?") + "“ ist in dieser Version noch nicht verfügbar.";

        private ChampionClass FirstUnlocked()
        {
            for (int i = 0; i < Champions.Length; i++)
                if (Champions[i] != null && !IsLocked(Champions[i].Class)) return Champions[i].Class;
            return ChampionClass.Mage;
        }

        // Eigener Champion ist unter der Raum-Stufe gesperrt → auf einen freien wechseln
        private void EnsureUnlockedChampion()
        {
            var np = NetPlayer.Local;
            if (np == null || !IsLocked(np.ChampionClass)) return;
            var c = FirstUnlocked();
            if (c != np.ChampionClass)
            {
                np.RequestChampion(c);
                GameSession.SelectedChampion = c;
                Select(c, false);
            }
        }

        private async void HostOnline()
        {
            if (_connecting || _loading || _view != NetView.Main) return;
            PrepareConnect();
            _connecting = true;
            _lastStatus = "Erstelle Raum …";
            SetView(NetView.Lobby);
            string code = await NetSession.Instance.HostOnlineAsync();
            if (this == null) return;
            _connecting = false;
            if (string.IsNullOrEmpty(code))
            {
                string err = _lastStatus;
                if (Net.IsRunning) await NetSession.Instance.ShutdownAsync();
                if (this == null) return;
                SetView(NetView.Main);
                ShowNetMessage(string.IsNullOrEmpty(err) || err == "Erstelle Raum …" ? "Raum konnte nicht erstellt werden." : err);
                return;
            }
            _lastStatus = null;
            NetLobby.PushDifficulty(GameSession.DifficultyId);
            RefreshLobby();
        }

        private void HostLan()
        {
            if (_connecting) return;
            PrepareConnect();
            if (NetSession.Instance.HostDirect())
            {
                _lastStatus = null;
                SetView(NetView.Lobby);
            }
            else if (JoinStatus != null) JoinStatus.text = "LAN-Host konnte nicht starten (Port " + NetSession.DefaultPort + " belegt?).";
        }

        private async void ConfirmJoin()
        {
            if (_connecting || _view != NetView.Join) return;
            string code = JoinCodeInput != null ? JoinCodeInput.text.Trim() : "";
            if (code.Length == 0)
            {
                if (JoinStatus != null) JoinStatus.text = "Bitte einen Raumcode eingeben.";
                if (JoinCodeInput != null) JoinCodeInput.ActivateInputField();
                return;
            }
            PrepareConnect();

            // Verdeckter Test-Weg: "ip:port" oder IP-Adresse → direkte Verbindung
            if (code.IndexOf(':') >= 0 || code.IndexOf('.') >= 0)
            {
                if (NetSession.Instance.JoinDirect(code.ToLowerInvariant()))
                {
                    _lastStatus = "Verbinde mit " + code + " …";
                    SetView(NetView.Lobby);
                }
                else if (JoinStatus != null) JoinStatus.text = "Verbindung zu " + code + " fehlgeschlagen.";
                return;
            }

            _connecting = true;
            SetJoinInteractable(false);
            if (JoinStatus != null) JoinStatus.text = "Verbinde …";
            bool ok = await NetSession.Instance.JoinOnlineAsync(code);
            if (this == null) return;
            _connecting = false;
            SetJoinInteractable(true);
            if (ok)
            {
                _lastStatus = null;
                SetView(NetView.Lobby);
            }
            else
            {
                if (JoinStatus != null) JoinStatus.text = string.IsNullOrEmpty(_lastStatus) ? "Beitritt fehlgeschlagen." : _lastStatus;
                if (JoinCodeInput != null) JoinCodeInput.ActivateInputField();
            }
        }

        private async void LeaveLobby()
        {
            if (_leaving) return;
            _leaving = true;
            try { await NetSession.Instance.ShutdownAsync(); }
            finally { _leaving = false; }
            if (this == null) return;
            SetView(NetView.Main);
        }

        private void ToggleReady()
        {
            var np = NetPlayer.Local;
            if (np == null || IsLocked(np.ChampionClass)) return;
            np.RequestReady(!np.Ready.Value);
        }

        // Host: Spiel für alle starten (alle Mitspieler bereit; der Host gilt als bereit)
        private void StartLobbyGame()
        {
            if (_loading || !CanStartLobbyGame()) return;
            // Host-Map muss freigeschaltet und ladbar sein (sonst Meldung statt Fehlstart)
            if (IsMapLocked(GameSession.Map)) { GameSession.MapId = OwnMap().Id; _selectedMap = OwnMap(); RefreshLobby(); }
            // Koop lädt per NGO-Szenenverwaltung – das braucht die Szene in den Build Settings
            if (!Application.CanStreamedLevelBeLoaded(GameSession.GameScene))
            {
                ShowNetMessage(MapMissingText(GameSession.Map));
                return;
            }
            var np = NetPlayer.Local;
            if (np != null) GameSession.SelectedChampion = np.ChampionClass;
            NetLobby.PushDifficulty(GameSession.DifficultyId);
            _loading = true;
            StartCoroutine(StartLobbyGameRoutine());
        }

        private IEnumerator StartLobbyGameRoutine()
        {
            yield return FadeOut();
            if (!Net.IsRunning || !Net.Manager.IsServer)
            {
                _loading = false;
                ResetFader();
                yield break;
            }
            NetSession.Instance.StartGame();
        }

        private bool CanStartLobbyGame()
        {
            if (!Net.IsRunning || !Net.Manager.IsServer || NetSession.Instance.IsBusy) return false;
            for (int i = 0; i < NetPlayer.All.Count; i++)
            {
                var p = NetPlayer.All[i];
                if (p == null || p.OwnerClientId == NetworkManager.ServerClientId) continue;
                if (!p.Ready.Value) return false;
            }
            return true;
        }

        private void SubmitName(string value)
        {
            string n = NetLobby.Clip(value);
            if (n.Length == 0)
            {
                if (LobbyNameInput != null) LobbyNameInput.SetTextWithoutNotify(NetPlayer.LocalPlayerName);
                return;
            }
            NetPlayer.LocalPlayerName = n;
            if (NetLobby.Local != null) NetLobby.Local.RequestName(n);
        }

        private void CopyCode()
        {
            string code = NetSession.Exists ? NetSession.Instance.RoomCode : null;
            if (string.IsNullOrEmpty(code)) return;
            GUIUtility.systemCopyBuffer = code;
            if (_copyLabel != null) _copyLabel.text = "Kopiert!";
            _copyFeedbackTimer = 1.5f;
        }

        private void HandleNetStatus(string status)
        {
            _lastStatus = status;
            if (_view == NetView.Join && JoinStatus != null) JoinStatus.text = status;
            else if (_view == NetView.Lobby) RefreshLobby();
        }

        private void HandleNetDisconnected(string reason)
        {
            if (this == null) return;
            NetSession.LastDisconnectReason = null; // wird hier direkt angezeigt
            _loading = false;
            ResetFader();
            if (_view != NetView.Main) SetView(NetView.Main);
            ShowNetMessage(reason);
        }

        private void HandleRoomDifficultyChanged()
        {
            RefreshDifficulty();
            RefreshLocks();
            if (_view == NetView.Lobby)
            {
                EnsureUnlockedChampion();
                RefreshLobby();
            }
        }

        private void ShowNetMessage(string text, float duration = 10f)
        {
            if (NetMessage == null) return;
            bool show = !string.IsNullOrEmpty(text);
            NetMessage.gameObject.SetActive(show);
            if (show)
            {
                NetMessage.text = text;
                RaiseNetMessage();
            }
            _messageTimer = show ? duration : 0f;
        }

        // Meldung sichtbar halten: in der Reihenfolge nach oben (unter den Überblender) und – weil MainMenuMeta die
        // Ziel-Leiste („MetaStrip“) zur Laufzeit hinter dem Überblender anhängt und sie genau über der Meldung liegt –
        // knapp über die Leiste schieben. Vorher lag z. B. „Verbindung zum Host verloren.“ unsichtbar dahinter.
        private readonly Vector3[] _stripCorners = new Vector3[4];
        private void RaiseNetMessage()
        {
            if (NetMessage == null) return;
            var parent = NetMessage.transform.parent;
            if (parent == null) return;
            int top = parent.childCount - 1;
            if (Fader != null && Fader.transform.parent == parent) top = Fader.transform.GetSiblingIndex() - 1;
            top = Mathf.Max(0, top);
            if (NetMessage.transform.GetSiblingIndex() < top) NetMessage.transform.SetSiblingIndex(top);

            var strip = parent.Find("MetaStrip") as RectTransform;
            if (strip == null || !strip.gameObject.activeInHierarchy) return;
            strip.GetWorldCorners(_stripCorners); // 0 unten links, 1 oben links
            var rt = NetMessage.rectTransform;
            float below = rt.rect.height * rt.pivot.y * rt.lossyScale.y; // Abstand Drehpunkt → Unterkante
            float wanted = _stripCorners[1].y + below + 6f * rt.lossyScale.y;
            Vector3 pos = rt.position;
            if (pos.y - below < _stripCorners[1].y && Mathf.Abs(pos.y - wanted) > 0.5f) rt.position = new Vector3(pos.x, wanted, pos.z);
        }

        private void UpdateNetwork()
        {
            if (!_netInitialized) return;
            float dt = Time.unscaledDeltaTime;

            if (_messageTimer > 0f)
            {
                RaiseNetMessage();
                _messageTimer -= dt;
                if (_messageTimer <= 0f && NetMessage != null) NetMessage.gameObject.SetActive(false);
            }
            if (_copyFeedbackTimer > 0f)
            {
                _copyFeedbackTimer -= dt;
                if (_copyFeedbackTimer <= 0f && _copyLabel != null) _copyLabel.text = _copyLabelText;
            }

            if (_view != NetView.Lobby) return;
            _lobbyTime += dt;

            // Verbindung weg (z. B. Direktverbindung gescheitert, Host hat den Raum geschlossen) → Hauptmenü
            var ns = NetSession.Instance;
            if (!_connecting && !_leaving && !_loading && !ns.IsBusy && !Net.IsRunning && _lobbyTime > 1f)
            {
                string reason = !string.IsNullOrEmpty(NetSession.LastDisconnectReason) ? NetSession.LastDisconnectReason : "Verbindung beendet.";
                NetSession.LastDisconnectReason = null;
                SetView(NetView.Main);
                ShowNetMessage(reason);
                return;
            }

            // Bereit-Status, Spielerzahl usw. regelmäßig nachziehen (Events decken nicht alles ab)
            _lobbyRefreshTimer -= dt;
            if (_lobbyRefreshTimer <= 0f)
            {
                _lobbyRefreshTimer = 0.25f;
                RefreshLobby();
            }
        }

        private void RefreshLobby()
        {
            if (_view != NetView.Lobby || !_netInitialized) return;
            var ns = NetSession.Instance;
            bool running = Net.IsRunning;
            bool isHost = running && Net.Manager.IsServer;
            var local = NetPlayer.Local;

            // Raumcode
            string code = ns.RoomCode;
            if (LobbyCodeLabel != null) LobbyCodeLabel.text = ns.Mode == NetMode.Direct ? "Adresse (LAN)" : "Raumcode";
            if (LobbyCodeText != null)
            {
                LobbyCodeText.text = string.IsNullOrEmpty(code) ? "· · ·" : code;
                LobbyCodeText.fontSize = !string.IsNullOrEmpty(code) && code.Length > 10 ? 44f : 76f;
            }
            if (CopyCodeButton != null) CopyCodeButton.interactable = !string.IsNullOrEmpty(code);

            // Spielerliste
            int others = 0, ready = 0;
            for (int i = 0; i < NetPlayer.All.Count; i++)
            {
                var p = NetPlayer.All[i];
                if (p == null || p.OwnerClientId == NetworkManager.ServerClientId) continue;
                others++;
                if (p.Ready.Value) ready++;
            }
            for (int i = 0; i < LobbyRows.Length; i++)
            {
                var row = LobbyRows[i];
                if (row == null) continue;
                var p = i < NetPlayer.All.Count ? NetPlayer.All[i] : null;
                FillLobbyRow(row, p);
            }

            // Eigene Knöpfe
            if (ReadyButton != null)
            {
                ReadyButton.gameObject.SetActive(running && !isHost);
                bool r = local != null && local.Ready.Value;
                ReadyButton.interactable = local != null && !IsLocked(local.ChampionClass);
                if (_readyLabel != null) _readyLabel.text = r ? "Nicht bereit" : "Bereit";
            }
            if (StartButton != null)
            {
                StartButton.gameObject.SetActive(isHost);
                StartButton.interactable = CanStartLobbyGame() && !_loading;
                if (_startLabel != null) _startLabel.text = "Spiel starten";
            }
            if (LobbyNameInput != null) LobbyNameInput.interactable = local != null && NetLobby.Local != null;
            SetDifficultyInteractable(!running || isHost);

            // Map des Raums: beim Client die Map des Hosts (NetLobby.RoomMapId), beim Host die eigene Wahl
            var roomMap = running && !isHost ? MapRegistry.Get(NetLobby.RoomMapId) : SelectedMap;
            if (roomMap != _selectedMap)
            {
                _selectedMap = roomMap;
                RefreshMaps();
            }

            // Schwierigkeit + Map
            if (LobbyDifficultyText != null)
            {
                var d = GameSession.Difficulty;
                if (!LobbyDifficultyText.enableAutoSizing)
                {
                    LobbyDifficultyText.fontSizeMax = LobbyDifficultyText.fontSize;
                    LobbyDifficultyText.fontSizeMin = 16f;
                    LobbyDifficultyText.enableAutoSizing = true;
                }
                LobbyDifficultyText.text = "Schwierigkeit: <b>" + d.DisplayName + "</b>  ·  Karte: <b>" + roomMap.DisplayName + "</b>" +
                    (isHost ? (MobilePlatform.TouchMode ? "" : "  <size=80%>(Q/E · M)</size>") : "  <size=80%>– wählt der Host</size>");
            }

            // Status
            if (LobbyStatus != null)
            {
                string s;
                if (_connecting || ns.IsBusy) s = string.IsNullOrEmpty(_lastStatus) ? "Verbinde …" : _lastStatus;
                else if (!running || local == null) s = string.IsNullOrEmpty(_lastStatus) ? "Verbinde …" : _lastStatus;
                else if (isHost)
                {
                    if (others == 0) s = "Warte auf Mitspieler – teile den Raumcode.";
                    else if (ready < others) s = $"{ready}/{others} Mitspieler bereit";
                    else s = "Alle bereit – starte das Spiel!";
                }
                else if (IsLocked(local.ChampionClass)) s = "Dein Champion ist auf dieser Stufe gesperrt – wähle einen anderen.";
                else s = local.Ready.Value ? "Bereit – warte auf den Host …"
                    : MobilePlatform.TouchMode ? "Wähle deinen Champion und tippe auf „Bereit“." : "Wähle deinen Champion und klicke auf „Bereit“.";
                LobbyStatus.text = s;
            }

            // Karten-Hervorhebung folgt der eigenen (vom Server bestätigten) Wahl
            if (local != null && local.ChampionClass != _selected && !IsLocked(local.ChampionClass) && !IsLocked(_selected)
                && _lobbyTime > 0.5f && Time.unscaledTime - _champRequestTime > 1f)
            {
                _selected = local.ChampionClass;
                GameSession.SelectedChampion = _selected;
                foreach (var card in Cards)
                {
                    if (card == null) continue;
                    bool sel = card.Class == _selected;
                    if (card.Frame != null && CardNormalSprite != null && CardSelectedSprite != null)
                        card.Frame.sprite = sel ? CardSelectedSprite : CardNormalSprite;
                    if (card.Button != null) card.Button.transform.localScale = sel ? Vector3.one * 1.06f : Vector3.one;
                }
                if (Stage != null) Stage.Focus(_selected, false);
                RefreshLocks();
            }
        }

        private void FillLobbyRow(LobbyRow row, NetPlayer p)
        {
            if (row.Root != null && !row.Root.activeSelf) row.Root.SetActive(true);
            bool has = p != null;
            if (row.Background != null) row.Background.color = has ? Color.white : EmptyRowColor;
            if (row.HostBadge != null) row.HostBadge.SetActive(has && p.OwnerClientId == NetworkManager.ServerClientId);

            if (!has)
            {
                if (row.Name != null) row.Name.text = "<color=#7a6a5a><i>Freier Platz</i></color>";
                if (row.Champion != null) row.Champion.text = "";
                if (row.State != null) row.State.text = "";
                if (row.Portrait != null) row.Portrait.gameObject.SetActive(false);
                if (row.Initial != null) { row.Initial.gameObject.SetActive(true); row.Initial.text = "?"; }
                if (row.PortraitBg != null) row.PortraitBg.color = new Color(0.55f, 0.5f, 0.45f, 0.6f);
                return;
            }

            var def = Def(p.ChampionClass);
            string name = string.IsNullOrEmpty(p.DisplayName) ? "Spieler " + (p.Slot + 1) : p.DisplayName;
            if (row.Name != null) row.Name.text = p.IsLocal ? name + " <size=75%><color=#7a4f2a>(du)</color></size>" : name;
            if (row.Champion != null) row.Champion.text = def != null ? def.DisplayName : p.ChampionClass.ToString();
            bool hasPortrait = def != null && def.Portrait != null;
            if (row.Portrait != null)
            {
                row.Portrait.gameObject.SetActive(hasPortrait);
                if (hasPortrait) row.Portrait.sprite = def.Portrait;
            }
            if (row.Initial != null)
            {
                row.Initial.gameObject.SetActive(!hasPortrait);
                row.Initial.text = def != null && !string.IsNullOrEmpty(def.DisplayName) ? def.DisplayName.Substring(0, 1) : "?";
            }
            if (row.PortraitBg != null) row.PortraitBg.color = def != null ? Color.Lerp(def.AccentColor, Color.white, 0.15f) : Color.gray;
            if (row.State != null)
            {
                if (p.OwnerClientId == NetworkManager.ServerClientId) { row.State.text = "Bereit"; row.State.color = ReadyColor; }
                else if (p.Ready.Value) { row.State.text = "Bereit"; row.State.color = ReadyColor; }
                else { row.State.text = "wählt …"; row.State.color = NotReadyColor; }
            }
        }

        public void Quit()
        {
#if UNITY_EDITOR
            if (Application.isPlaying) UnityEditor.EditorApplication.isPlaying = false;
#else
            if (Application.platform != RuntimePlatform.IPhonePlayer) Application.Quit();
#endif
        }

        // ---------------- Einstellungen ----------------

        public void ShowSettings(bool show)
        {
            if (SettingsPanel != null) SettingsPanel.SetActive(show);
            if (show)
            {
                CompactSettingsRows();
                SyncSettings();
            }
            if (!Application.isPlaying || EventSystem.current == null) return;
            if (show && MasterSlider != null) EventSystem.current.SetSelectedGameObject(MasterSlider.gameObject);
            else if (!show && SettingsButton != null) EventSystem.current.SetSelectedGameObject(SettingsButton.gameObject);
        }

        private void InitSettings()
        {
            SetupSlider(MasterSlider, MasterValue, v =>
            {
                if (GameAudio.Instance != null) GameAudio.Instance.SetMaster(v);
                else SavePref(GameAudio.PrefMaster, v);
            });
            SetupSlider(MusicSlider, MusicValue, v =>
            {
                if (GameAudio.Instance != null) GameAudio.Instance.SetMusic(v);
                else SavePref(GameAudio.PrefMusic, v);
            });
            SetupSlider(SfxSlider, SfxValue, v =>
            {
                if (GameAudio.Instance != null) GameAudio.Instance.SetSfx(v);
                else SavePref(GameAudio.PrefSfx, v);
            });

            if (FullscreenToggle != null)
            {
                FullscreenToggle.onValueChanged.AddListener(v =>
                {
                    Screen.fullScreen = v;
                    PlayerPrefs.SetInt(PrefFullscreen, v ? 1 : 0);
                    PlayerPrefs.Save();
                });

                // Tipps (Sprint 5): Schalter „Tipps anzeigen“ + Knopf „Tipps zurücksetzen“ als Kopie der Vollbild-Zeile
                var row = FullscreenToggle.transform.parent;
                var copy = Instantiate(row.gameObject, row.parent);
                copy.name = "HintsRow";
                _hintsToggle = copy.GetComponentInChildren<Toggle>(true);
                var label = copy.transform.Find("Label");
                var tmp = label != null ? label.GetComponent<TextMeshProUGUI>() : null;
                if (tmp != null) tmp.text = "Tipps anzeigen";
                if (_hintsToggle != null)
                {
                    _hintsToggle.onValueChanged.RemoveAllListeners();
                    _hintsToggle.onValueChanged.AddListener(v => HintManager.Enabled = v);
                }
                _hintReset = HintResetButton.Attach(copy.transform, SettingsBackButton);

                // Schalter „Intro-Film zeigen“ (Film zum Start von Welle 1, IntroCutscene) als weitere Kopie
                var introRow = Instantiate(row.gameObject, row.parent);
                introRow.name = "IntroRow";
                _introToggle = introRow.GetComponentInChildren<Toggle>(true);
                var introLabel = introRow.transform.Find("Label");
                var introTmp = introLabel != null ? introLabel.GetComponent<TextMeshProUGUI>() : null;
                if (introTmp != null) introTmp.text = "Intro-Film zeigen";
                if (_introToggle != null)
                {
                    _introToggle.onValueChanged.RemoveAllListeners();
                    _introToggle.onValueChanged.AddListener(v => IntroCutscene.Enabled = v);
                }
                // Fünf statt vier Zeilen: Abstand verkleinern, damit alles im festen Zeilenbereich bleibt
                var layout = row.parent.GetComponent<VerticalLayoutGroup>();
                if (layout != null) layout.spacing = Mathf.Min(layout.spacing, 10f);
            }
            SyncSettings();
        }

        // Mehr als fünf sichtbare Zeilen (PC: Vollbild + Tipps + Intro-Film) passen mit 64er-Zeilen nicht in den festen
        // Zeilenbereich – sie liefen sonst in den Hinweis darunter. Dann Zeilen und Abstände verkleinern (wie
        // PauseMenuUI.CompactRows). Touch (ohne Vollbild-Zeile) bleibt bei fünf Zeilen unverändert.
        private void CompactSettingsRows()
        {
            var rows = FullscreenToggle != null ? FullscreenToggle.transform.parent.parent as RectTransform : null;
            var layout = rows != null ? rows.GetComponent<VerticalLayoutGroup>() : null;
            if (layout == null) return;
            int count = 0;
            foreach (RectTransform c in rows) if (c.gameObject.activeSelf) count++;
            if (count <= 5) return;
            float avail = rows.rect.height;
            const float spacing = 6f;
            const int pad = 4;
            float rowH = Mathf.Floor((avail - 2 * pad - (count - 1) * spacing) / count);
            layout.spacing = spacing;
            layout.padding = new RectOffset(layout.padding.left, layout.padding.right, pad, pad);
            foreach (RectTransform c in rows)
            {
                if (!c.gameObject.activeSelf) continue;
                float h = Mathf.Min(c.sizeDelta.y, rowH);
                c.sizeDelta = new Vector2(c.sizeDelta.x, h);
                var le = c.GetComponent<LayoutElement>();
                if (le != null) { le.preferredHeight = h; le.minHeight = Mathf.Min(le.minHeight, h); }
            }
        }

        private static void SavePref(string key, float v)
        {
            PlayerPrefs.SetFloat(key, Mathf.Clamp01(v));
            PlayerPrefs.Save();
        }

        private static void SetupSlider(Slider slider, TextMeshProUGUI label, System.Action<float> apply)
        {
            if (slider == null) return;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.onValueChanged.AddListener(v =>
            {
                apply(v);
                SetPercent(label, v);
            });
        }

        // Regler auf aktuelle Werte setzen (ohne Events); ohne GameAudio direkt aus den PlayerPrefs
        private void SyncSettings()
        {
            var ga = GameAudio.Instance;
            SyncSlider(MasterSlider, MasterValue, ga != null ? ga.MasterVolume : PlayerPrefs.GetFloat(GameAudio.PrefMaster, 1f));
            SyncSlider(MusicSlider, MusicValue, ga != null ? ga.MusicLevel : PlayerPrefs.GetFloat(GameAudio.PrefMusic, 1f));
            SyncSlider(SfxSlider, SfxValue, ga != null ? ga.SfxVolume : PlayerPrefs.GetFloat(GameAudio.PrefSfx, 1f));
            if (FullscreenToggle != null) FullscreenToggle.SetIsOnWithoutNotify(Screen.fullScreen);
            if (_hintsToggle != null) _hintsToggle.SetIsOnWithoutNotify(HintManager.Enabled);
            if (_introToggle != null) _introToggle.SetIsOnWithoutNotify(IntroCutscene.Enabled);
            HintResetButton.ResetLabel(_hintReset);
        }

        private Toggle _hintsToggle, _introToggle;
        private Button _hintReset;

        private static void SyncSlider(Slider slider, TextMeshProUGUI label, float v)
        {
            if (slider != null) slider.SetValueWithoutNotify(v);
            SetPercent(label, v);
        }

        private static void SetPercent(TextMeshProUGUI label, float v)
        {
            if (label != null) label.text = (v * 100f).ToString("0", Inv) + " %";
        }
    }
}
