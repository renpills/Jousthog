using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;

namespace Jousting;

public partial class Boot : Control
{
    private const string _ClearTextTag = "<CLEAR_TEXT>";

    [Export(PropertyHint.File, "*.txt")] private string _filePath = "res://bootsplash.txt";

    [Export(PropertyHint.File, "*.tscn")] private string _scenePath = "uid://bgbh8yyh3ta1l";

    [ExportGroup("Node Paths")]
    [Export] private NodePath _soundPath = "BootSound";
    [Export] private NodePath _outputPath = "Output";

    private AudioStreamPlayer _sound = null;
    private Label _output = null;

    private static readonly List<(float duration, string text)> _lines = [];

    public override void _Ready()
    {
        _sound = GetNode<AudioStreamPlayer>(_soundPath);
        _output = GetNode<Label>(_outputPath);

        LoadCsvFile();
        StartBootSequence();
    }

    public override void _Input(InputEvent @event)
    {
        if (@event.IsPressed() && !@event.IsEcho())
            LoadTitleScene();
    }

    #region Loading
    private void LoadCsvFile()
    {
        var file = FileAccess.Open(_filePath, FileAccess.ModeFlags.Read);
        if (file == null)
        {
            GD.PushError($"Could not open the .csv file '{_filePath}' ({FileAccess.GetOpenError()})");
            _lines.Clear();
            return;
        }

        while (!file.EofReached())
        {
            string[] row = file.GetCsvLine();
            if (row.Length < 2) continue;

            string duration = row[0].StripEdges().TrimPrefix("\ufeff"); // tolerate byte order mark
            if (!duration.IsValidFloat()) continue; // header row or bad data

            var lineText = string.Join(',', row[1..]);
            _lines.Add((duration.ToFloat(), lineText));
        }
    }
    #endregion

    #region Display
    private async void StartBootSequence()
    {
        if (_lines.Count < 1) return;

        _sound.Play();
        _output.Text = "";

        foreach (var (duration, text) in _lines)
        {
            if (text.StripEdges() == _ClearTextTag)
            {
                _output.Text = "";
                await Time(duration);
                continue;
            }

            string prefix = _output.Text == "" ? _output.Text : _output.Text + "\n";
            _output.Text = prefix + text;
            await Time(duration);
        }

        GD.Print("Sequence ended");
        _output.Text = "";

        LoadTitleScene();
    }
    #endregion

    #region Helpers
    private async Task Time(float duration)
    {
        if (duration > 0f)
        {
            await ToSignal(GetTree().CreateTimer(duration), SceneTreeTimer.SignalName.Timeout);
        }
        else
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    private void LoadTitleScene()
    {
        GetTree().ChangeSceneToFile(_scenePath);
    }
    #endregion

}
