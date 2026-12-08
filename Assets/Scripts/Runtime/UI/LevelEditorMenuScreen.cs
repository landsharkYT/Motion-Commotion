using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MotionCommotion
{
    /// <summary>
    /// Level Editor menu: lists the project's level files, shows the selected level's description, preview and creator,
    /// and opens the level editor for the selected level or a new one. The fixed interface is authored in
    /// Assets/Prefabs/UI/LevelEditorMenuUI.prefab; each list row is an instance of LevelListRow.prefab.
    /// </summary>
    public sealed class LevelEditorMenuScreen : MonoBehaviour
    {
        public const float NumberColumnWidth = 72, RowHeight = 52;
        private static readonly Color RowColor = Color.white, SelectedRowColor = new Color(.80f, .97f, 1f);
        private static readonly Color TextColor = new Color(.12f, .14f, .16f), MutedColor = new Color(.45f, .47f, .5f), ErrorColor = new Color(.65f, .08f, .08f);

        [Tooltip("Row prefab with child Texts named Number and Name.")]
        [SerializeField] private Button rowTemplate;
        [SerializeField] private SceneNavigator navigator;
        [SerializeField] private ArtLibrary art;
        [SerializeField] private RectTransform rows;
        [SerializeField] private Text emptyList, levelName, description, previewEmpty, creator;
        [SerializeField] private Image preview;
        [SerializeField] private Button back, editSelected, newLevel;

        private readonly List<Button> rowButtons = new List<Button>();
        private List<LoadedLevelFile> levels = new List<LoadedLevelFile>();

        public IReadOnlyList<LoadedLevelFile> Levels => levels;
        public int SelectedIndex { get; private set; } = -1;
        public LoadedLevelFile Selected => SelectedIndex >= 0 ? levels[SelectedIndex] : null;

        private void Start()
        {
            back.onClick.AddListener(navigator.BackToSelection);
            editSelected.onClick.AddListener(EditSelected);
            newLevel.onClick.AddListener(NewLevel);
            Show(LevelFileReader.LoadAll());
        }

        /// <summary>Replaces the list and selects the first level.</summary>
        public void Show(IEnumerable<LoadedLevelFile> files)
        {
            levels = new List<LoadedLevelFile>(files);
            foreach (var row in rowButtons) { row.gameObject.SetActive(false); Destroy(row.gameObject); }
            rowButtons.Clear();
            for (int i = 0; i < levels.Count; i++) rowButtons.Add(MakeRow(i, levels[i]));
            emptyList.gameObject.SetActive(levels.Count == 0);
            Select(levels.Count > 0 ? 0 : -1);
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(levels.Count > 0 ? rowButtons[0].gameObject : newLevel.gameObject);
        }

        public void Select(int index)
        {
            SelectedIndex = index >= 0 && index < levels.Count ? index : -1;
            for (int i = 0; i < rowButtons.Count; i++) rowButtons[i].targetGraphic.color = i == SelectedIndex ? SelectedRowColor : RowColor;
            var file = Selected;
            editSelected.interactable = file != null && file.IsValid;
            if (file == null) ShowNothing();
            else if (!file.IsValid) ShowBroken(file);
            else ShowLevel(file.Level);
        }

        private void ShowNothing()
        {
            levelName.text = "No level selected";
            SetText(description, "Choose a level from the list, or start a new one.", MutedColor);
            SetPreview(null);
            SetText(creator, "", TextColor);
        }

        private void ShowBroken(LoadedLevelFile file)
        {
            levelName.text = file.FileName + ".json";
            var text = new StringBuilder("This level file can't be read:");
            foreach (var error in file.Errors) text.Append("\n• ").Append(error);
            SetText(description, text.ToString(), ErrorColor);
            SetPreview(null);
            SetText(creator, "", TextColor);
        }

        private void ShowLevel(LevelFile level)
        {
            levelName.text = level.Name;
            bool hasDescription = level.Description.Trim().Length > 0;
            SetText(description, hasDescription ? level.Description : "No description.", hasDescription ? TextColor : MutedColor);
            SetPreview(level.Preview);
            SetText(creator, CreatorText(level), TextColor);
        }

        /// <summary>Creator panel text: name, dates and notes, skipping empty fields.</summary>
        public static string CreatorText(LevelFile level)
        {
            var text = new StringBuilder(level.Creator.Trim().Length > 0 ? level.Creator.Trim() : "Unknown creator");
            if (level.Created.Trim().Length > 0) text.Append("\nCreated: ").Append(level.Created.Trim());
            if (level.Updated.Trim().Length > 0) text.Append("\nUpdated: ").Append(level.Updated.Trim());
            if (level.Notes.Trim().Length > 0) text.Append("\n\n").Append(level.Notes.Trim());
            return text.ToString();
        }

        private void SetPreview(string key)
        {
            Sprite sprite = null;
            bool found = key != null && art && art.TryGet(key, out sprite);
            preview.sprite = found ? sprite : null;
            preview.enabled = found;
            previewEmpty.gameObject.SetActive(!found);
            previewEmpty.text = key == null ? "No preview" : $"Preview \"{key}\" is not in the Art Library";
        }

        private static void SetText(Text label, string text, Color color) { label.text = text; label.color = color; }

        private void EditSelected()
        {
            var file = Selected;
            if (file == null || !file.IsValid) return;
            LevelEditorSession.Edit(file.FileName);
            navigator.OpenLevelEditor();
        }

        private void NewLevel()
        {
            LevelEditorSession.New();
            navigator.OpenLevelEditor();
        }

        private Button MakeRow(int index, LoadedLevelFile file)
        {
            var button = Instantiate(rowTemplate, rows); button.name = "Row" + (index + 1);
            button.targetGraphic.color = RowColor;
            button.transform.Find("Number").GetComponent<Text>().text = (index + 1).ToString();
            var title = button.transform.Find("Name").GetComponent<Text>();
            title.text = file.IsValid ? file.Level.Name : file.FileName + ".json  (can't be read)";
            title.color = file.IsValid ? TextColor : ErrorColor;
            button.onClick.AddListener(() => Select(index));
            return button;
        }
    }
}
