using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(-200)]
public class GameMenu : MonoBehaviour
{
    [SerializeField] GameObject panel;
    [SerializeField] Button resume, surrender, leave;
    [SerializeField] MatchManager match;

    public static bool IsOpen { get; private set; }

    void Awake()
    {
        IsOpen = false;
        panel.SetActive(false);
        resume.onClick.AddListener(() => Show(false));
        surrender.onClick.AddListener(() => { Show(false); match.Surrender(); });
        leave.onClick.AddListener(Leave);
        AddSettingsButton();
    }

    void Update()
    {
        var kb = Chat.Keys;
        if (Controls.Down(Act.QuickSave)) QuickSave();
        if (Controls.Down(Act.QuickLoad)) QuickLoad();
        AutoSave();
        if (kb == null || !kb.escapeKey.wasPressedThisFrame || match.IsOver || SettingsPanel.IsOpen || SaveSlotsPanel.IsOpen || Encyclopedia.IsOpen || Hud.HelpOpen || SiloTargeting.Active) return;
        if (!IsOpen && (BuildingPlacer.MenuOpen || BuildingPlacer.Placing)) return;
        Show(!IsOpen);
    }

    void Show(bool open)
    {
        IsOpen = open;
        panel.SetActive(open);
        if (!Net.Online) Time.timeScale = open ? 0f : 1f;
        surrender.gameObject.SetActive(Net.Online);
        saveButton.gameObject.SetActive(!Net.Online);
        loadButton.gameObject.SetActive(!Net.Online);
        loadButton.interactable = SaveSystem.HasAnySave;
    }

    Button saveButton, loadButton;

    void AddSettingsButton()
    {
        Vector2 at = ((RectTransform)leave.transform).anchoredPosition;
        Button Add(string label, UnityEngine.Events.UnityAction action)
        {
            var b = Instantiate(resume, resume.transform.parent);
            b.name = label;
            b.GetComponentInChildren<Text>().text = label.ToUpper();
            b.onClick = new Button.ButtonClickedEvent();
            b.onClick.AddListener(action);
            ((RectTransform)b.transform).anchoredPosition = at;
            at += new Vector2(0f, -80f);
            return b;
        }
        Add("Settings", () => SettingsPanel.Open(panel.transform));
        Add("Database", () => Encyclopedia.Open(panel.transform));
        saveButton = Add("Save game", () => { if (!Offline()) return; SaveSlotsPanel.Open(panel.transform, saving: true, onSaved: () => Show(false)); });
        loadButton = Add("Load game", () => { if (!Offline()) return; SaveSlotsPanel.Open(panel.transform, saving: false); });
        HoloSkin.Button(loadButton, HoloUI.ButtonStyle.Gold);
        float down = at.y - ((RectTransform)leave.transform).anchoredPosition.y;
        foreach (var other in new[] { leave, surrender }) ((RectTransform)other.transform).anchoredPosition += new Vector2(0f, down);    }

    static bool Offline()
    {
        if (Net.Online) Alerts.Show("Saving and loading are offline only", Alerts.Warn, 2f);
        else if (Mission.Active || Tutorial.Active) { Alerts.Show("Saving is off during missions", Alerts.Warn, 2f); return false; }
        return !Net.Online;
    }

    void QuickSave()
    {
        if (!Offline() || match.IsOver) return;
        SaveSystem.Save(SaveSystem.LastSlot);
        Alerts.Show($"Quick saved to slot {SaveSystem.LastSlot}", Alerts.Good);
    }

    float nextAuto;

    void AutoSave()
    {
        int minutes = GameSettings.AutoSaveMinutes;
        if (minutes <= 0 || Net.Online || Mission.Active || Tutorial.Active || match.IsOver || Health.Fallen.Contains(0)) return;
        if (nextAuto <= 0f) nextAuto = Time.time + minutes * 60f;
        if (Time.time < nextAuto) return;
        nextAuto = Time.time + minutes * 60f;
        SaveSystem.Save(SaveSystem.Auto);
        Alerts.Show("Autosaved", Alerts.Info, 1.5f);
    }

    void QuickLoad()
    {
        if (!Offline()) return;
        int slot = SaveSystem.NewestSlot;
        if (slot < 0) Alerts.Show("No saved game yet (F5 saves)", Alerts.Warn, 2f);
        else SaveSystem.LoadGame(slot);
    }

    void Leave()
    {
        Show(false);
        if (Net.Online) match.BackToMenu();
        else { Skirmish.Active = Tutorial.Active = false; Skirmish.ElapsedBefore = 0f; LoadingScreen.Load(0); }
    }
}
