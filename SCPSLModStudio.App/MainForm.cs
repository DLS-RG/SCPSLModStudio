using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using SCPSLModStudio.Core;

namespace SCPSLModStudio.App
{
    public class MainForm : Form
    {
        private readonly ModManager _manager = new();
        private readonly string _profilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "SCPSLModStudio",
            "mods.json");

        private readonly TextBox _gameDirBox = new() { ReadOnly = true };
        private readonly ListView _listView = new()
        {
            View = View.Details,
            FullRowSelect = true,
            GridLines = true
        };
        private readonly ComboBox _kindBox = new() { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly TextBox _nameBox = new();
        private readonly TextBox _sourceBox = new() { ReadOnly = true };
        private readonly TextBox _targetBox = new();
        private readonly Label _statusLabel = new() { AutoSize = true, Text = "Готово" };

        public MainForm()
        {
            Text = "SCPSL Mod Studio — Текстуры и Аудио";
            Size = new Size(860, 540);
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(760, 480);

            BuildUi();
            _manager.LoadProfile(_profilePath);
            RefreshList();
        }

        private void BuildUi()
        {
            var topPanel = new Panel { Dock = DockStyle.Top, Height = 52, Padding = new Padding(10) };
            var dirLabel = new Label { Text = "Папка игры:", AutoSize = true, Location = new Point(10, 16) };
            _gameDirBox.Location = new Point(95, 13);
            _gameDirBox.Width = 580;
            _gameDirBox.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            var browseDirBtn = new Button { Text = "Выбрать...", Location = new Point(685, 11), Width = 140, Anchor = AnchorStyles.Top | AnchorStyles.Right };
            browseDirBtn.Click += (_, _) => ChooseGameFolder();
            topPanel.Controls.AddRange(new Control[] { dirLabel, _gameDirBox, browseDirBtn });

            _listView.Dock = DockStyle.Fill;
            _listView.Columns.Add("Название", 180);
            _listView.Columns.Add("Тип", 90);
            _listView.Columns.Add("Исходный файл", 260);
            _listView.Columns.Add("Путь в игре", 270);

            var addPanel = new Panel { Dock = DockStyle.Bottom, Height = 165, Padding = new Padding(10) };

            _kindBox.Items.AddRange(new object[] { "Текстура (.png/.jpg)", "Аудио (.wav/.ogg/.mp3)" });
            _kindBox.SelectedIndex = 0;

            var lblName = new Label { Text = "Название:", Location = new Point(10, 12), AutoSize = true };
            _nameBox.Location = new Point(110, 9);
            _nameBox.Width = 230;

            var lblKind = new Label { Text = "Тип:", Location = new Point(360, 12), AutoSize = true };
            _kindBox.Location = new Point(400, 9);
            _kindBox.Width = 180;

            var lblSource = new Label { Text = "Файл замены:", Location = new Point(10, 45), AutoSize = true };
            _sourceBox.Location = new Point(110, 42);
            _sourceBox.Width = 560;
            var pickFileBtn = new Button { Text = "Файл...", Location = new Point(680, 40), Width = 145 };
            pickFileBtn.Click += (_, _) => ChooseSourceFile();

            var lblTarget = new Label { Text = "Путь в игре:", Location = new Point(10, 78), AutoSize = true };
            _targetBox.Location = new Point(110, 75);
            _targetBox.Width = 560;
            _targetBox.PlaceholderText = "Например: Assets/Textures/wall_01.png или Assets/Audio/door.ogg";

            var addBtn = new Button { Text = "Добавить", Location = new Point(680, 73), Width = 145 };
            addBtn.Click += (_, _) => AddModEntry();

            var removeBtn = new Button { Text = "Удалить выбранное", Location = new Point(10, 115), Width = 160 };
            removeBtn.Click += (_, _) => RemoveSelected();

            var applyBtn = new Button { Text = "Применить моды", Location = new Point(510, 115), Width = 155 };
            applyBtn.Click += (_, _) => ApplyAll();

            var restoreBtn = new Button { Text = "Откатить бэкап", Location = new Point(675, 115), Width = 150 };
            restoreBtn.Click += (_, _) => RestoreAll();

            _statusLabel.Location = new Point(185, 120);

            addPanel.Controls.AddRange(new Control[]
            {
                lblName, _nameBox, lblKind, _kindBox,
                lblSource, _sourceBox, pickFileBtn,
                lblTarget, _targetBox, addBtn,
                removeBtn, _statusLabel, applyBtn, restoreBtn
            });

            Controls.Add(_listView);
            Controls.Add(topPanel);
            Controls.Add(addPanel);
        }

        private void ChooseGameFolder()
        {
            using var dlg = new FolderBrowserDialog { Description = "Выберите корневую папку игры" };
            if (dlg.ShowDialog() == DialogResult.OK)
                _gameDirBox.Text = dlg.SelectedPath;
        }

        private void ChooseSourceFile()
        {
            using var dlg = new OpenFileDialog();
            dlg.Filter = _kindBox.SelectedIndex == 0
                ? "Текстуры|*.png;*.jpg;*.jpeg;*.tga"
                : "Аудио|*.wav;*.ogg;*.mp3";

            if (dlg.ShowDialog() == DialogResult.OK)
            {
                _sourceBox.Text = dlg.FileName;
                if (string.IsNullOrWhiteSpace(_nameBox.Text))
                    _nameBox.Text = Path.GetFileNameWithoutExtension(dlg.FileName);
            }
        }

        private void AddModEntry()
        {
            try
            {
                var kind = _kindBox.SelectedIndex == 0 ? AssetKind.Texture : AssetKind.Audio;
                _manager.AddEntry(_nameBox.Text, kind, _sourceBox.Text, _targetBox.Text);
                _manager.SaveProfile(_profilePath);
                _nameBox.Clear();
                _sourceBox.Clear();
                _targetBox.Clear();
                RefreshList();
                _statusLabel.Text = "Запись добавлена";
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void RemoveSelected()
        {
            if (_listView.SelectedItems.Count == 0)
                return;

            string? id = _listView.SelectedItems[0].Tag as string;
            if (!string.IsNullOrEmpty(id) && _manager.RemoveEntry(id))
            {
                _manager.SaveProfile(_profilePath);
                RefreshList();
                _statusLabel.Text = "Запись удалена";
            }
        }

        private void ApplyAll()
        {
            try
            {
                int count = _manager.ApplyMods(_gameDirBox.Text);
                _statusLabel.Text = $"Применено файлов: {count}";
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RestoreAll()
        {
            try
            {
                int count = _manager.RestoreBackups(_gameDirBox.Text);
                _statusLabel.Text = $"Восстановлено из бэкапа: {count}";
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RefreshList()
        {
            _listView.Items.Clear();
            foreach (var entry in _manager.Entries)
            {
                var item = new ListViewItem(entry.Name) { Tag = entry.Id };
                item.SubItems.Add(entry.Kind == AssetKind.Texture ? "Текстура" : "Аудио");
                item.SubItems.Add(entry.SourceFilePath);
                item.SubItems.Add(entry.TargetRelativePath);
                _listView.Items.Add(item);
            }
        }
    }
}
