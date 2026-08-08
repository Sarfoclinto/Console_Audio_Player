using Console_Audio_Player.Models;
using Console_Audio_Player.Services;
using Spectre.Console;
using Color = Spectre.Console.Color;
using Panel = Spectre.Console.Panel;

using var player = new AudioPlayer();

string DefaultFolder = Environment.GetFolderPath(Environment.SpecialFolder.MyMusic);
AnsiConsole.Clear();

AnsiConsole.Write(new FigletText("Sherlock Player").Color(Color.Cyan1));
AnsiConsole.MarkupLine($"[grey]Default music folder:[/] [green]{DefaultFolder}[/]");

var choice = AnsiConsole.Prompt(
    new SelectionPrompt<string>()
    .Title("\nSelect [green]music source[/]:")
    .AddChoices("Use default folder", "Choose another folder", "Exit"));

if (choice == "Exit") return;

string? folder = choice switch
{
    "Use default folder" => DefaultFolder,
    _ => FolderPicker.PickFolder(DefaultFolder)
};

if (string.IsNullOrWhiteSpace(folder))
{
    AnsiConsole.MarkupLine("[red]No folder selected. Exiting.[/]");
    return;
}

bool recursive = AnsiConsole.Confirm("Scan subfolders?");
AnsiConsole.MarkupLine($"[green]Using:[/] {folder} {(recursive ? "[grey](recursive)[/]" : "")}");

List<Track> tracks = FileScanner.Scan(folder, recursive);

if (tracks.Count == 0)
{
    AnsiConsole.MarkupLine("[red]No audio files found.[/]");
    return;
}

var selected = AnsiConsole.Prompt(
    new SelectionPrompt<Track>()
        .Title($"Choose a [green]track[/] ({tracks.Count} found):")
        .PageSize(15)
        .AddChoices(tracks));

var playlist = new Playlist(tracks, tracks.IndexOf(selected));
string? errorMessage = null;

bool running = true;
bool showHelp = false;

void PlayCurrent()
{
    var track = playlist.CurrentTrack;
    if (track == null)
    {
        running = false;
        return;
    }
    try
    {
        errorMessage = null;
        player.Play(track.Path);
    }
    catch (Exception ex)
    {
        errorMessage = $"Error: {ex.Message}";
        if (playlist.HasNext)
        {
            playlist.Next();
            PlayCurrent();
        }
        else
        {
            running = false;
        }
    }
}

PlayCurrent();


player.PlaybackStopped += (_, _) =>
{
    if (!running) return;
    if (playlist.HasNext)
    {
        playlist.Next();
        PlayCurrent();
    }
    else
    {
        running = false;
    }
};

// Keyboard listener
_ = Task.Run(() =>
{
    while (running)
    {
        var keyInfo = Console.ReadKey(true);
        var key = keyInfo.Key;
        var mod = keyInfo.Modifiers;

        switch (key)
        {
            case ConsoleKey.Spacebar:
                player.TogglePause();
                break;
            case ConsoleKey.S:
                player.Stop();
                break;
            case ConsoleKey.N:
                if (playlist.HasNext)
                {
                    playlist.Next();
                    PlayCurrent();
                }
                break;
            case ConsoleKey.P:
                if (playlist.HasPrevious)
                {
                    playlist.Previous();
                    PlayCurrent();
                }
                break;
            case ConsoleKey.UpArrow:
                player.Volume += 0.05f;
                break;
            case ConsoleKey.DownArrow:
                player.Volume -= 0.05f;
                break;
            case ConsoleKey.RightArrow:
                player.SeekForward(mod.HasFlag(ConsoleModifiers.Shift) ? TimeSpan.FromSeconds(30) : TimeSpan.FromSeconds(5));
                break;
            case ConsoleKey.LeftArrow:
                player.SeekBackward(mod.HasFlag(ConsoleModifiers.Shift) ? TimeSpan.FromSeconds(30) : TimeSpan.FromSeconds(5));
                break;
            case ConsoleKey.R:
                playlist.ToggleRepeat();
                break;
            case ConsoleKey.M:
                playlist.ToggleShuffle();
                break;
            case ConsoleKey.H:
            case ConsoleKey.Oem2 when mod.HasFlag(ConsoleModifiers.Shift):
            case ConsoleKey.Oem2 when keyInfo.KeyChar == '?':
                showHelp = !showHelp;
                break;
            case ConsoleKey.Q:
                running = false;
                player.Stop();
                break;
        }
    }
});

// Live UI
AnsiConsole.Live(new Panel("Starting..."))
    .Start(ctx =>
    {
        while (running)
        {
            var track = playlist.CurrentTrack;
            if (track == null) break;

            var current = player.CurrentTime;
            var total = player.TotalTime;
            double percent = player.PlaybackPosition;

            // Progress bar
            int width = 40;
            int filled = (int)(percent * width);
            string bar = new string('█', filled) + new string('░', width - filled);

            // Stereo visualizer
            string BuildVisualizer(float lvl, int bars, int maxH)
            {
                float clamped = Math.Clamp(lvl * 6f, 0f, 1f);
                var heights = Enumerable.Range(0, bars).Select(i =>
                {
                    float center = 1f - MathF.Abs(i - bars / 2f) / (bars / 2f);
                    float value = clamped * (0.4f + center * 0.6f);
                    return Math.Max(1, (int)(value * maxH));
                });
                return string.Join(" ", heights.Select(h => new string('█', h)));
            }

            string leftVis = BuildVisualizer(player.LeftLevel, 14, 4);
            string rightVis = BuildVisualizer(player.RightLevel, 14, 4);

            // Volume bar
            int volWidth = 16;
            int volFilled = (int)(player.Volume * volWidth);
            string volBar = new string('█', volFilled) + new string('░', volWidth - volFilled);

            // Playlist view (surrounding tracks)
            var playlistLines = new List<string>();
            int startIdx = Math.Max(0, playlist.CurrentIndex - 2);
            int endIdx = Math.Min(playlist.Count - 1, playlist.CurrentIndex + 4);
            for (int i = startIdx; i <= endIdx; i++)
            {
                var t = playlist.Tracks[i];
                var prefix = i == playlist.CurrentIndex ? "▶" : " ";
                var color = i == playlist.CurrentIndex ? "bold yellow" : "grey";
                playlistLines.Add($"[{color}]{prefix} {i + 1,2}. {Markup.Escape(t.Name)}[/]");
            }

            // Now Playing
            string trackLine = errorMessage != null
                ? $"[red]{Markup.Escape(errorMessage)}[/]"
                : $"🎵 [bold yellow]{Markup.Escape(track.Name)}[/] [grey]{track.Extension}[/]";

            var nowPlaying = new Panel(
                $"{trackLine}\n" +
                $"[green]{current.ToString(@"mm\:ss")}[/] / [blue]{total.ToString(@"mm\:ss")}[/]  [green]{bar}[/] [white]{percent:P0}[/]\n" +
                $"[grey]L[/] [cyan]{leftVis}[/]\n" +
                $"[grey]R[/] [cyan]{rightVis}[/]\n" +
                $"[grey]Vol:[/] [cyan]{volBar}[/] [white]{player.Volume:P0}[/]   " +
                $"[grey]Repeat:[/] [yellow]{playlist.Repeat}[/]   " +
                $"[grey]Shuffle:[/] [yellow]{(playlist.IsShuffled ? "On" : "Off")}[/]")
            {
                Header = new PanelHeader("Now Playing"),
                Border = BoxBorder.Double
            };

            // Playlist panel
            var playlistPanel = new Panel(string.Join("\n", playlistLines))
            {
                Header = new PanelHeader($"Playlist  ({playlist.CurrentIndex} / {playlist.Count})"),
                Border = BoxBorder.Rounded
            };

            // Controls
            var controls = new Panel(
                Align.Center(
                    new Markup(
                        "[black on green] Space [/] Play/Pause   " +
                        "[black on red] S [/] Stop   " +
                        "[black on blue] N [/] Next   " +
                        "[black on blue] P [/] Previous   " +
                        "[black on green] ↑↓ [/] Vol   " +
                        "[black on green] ←→ [/] Seek   " +
                        "[black on yellow] R [/] Repeat   " +
                        "[black on yellow] M [/] Shuffle   " +
                        "[black on grey] ? [/] Help   " +
                        "[black on grey] Q [/] Quit")))
            {
                Header = new PanelHeader("Controls"),
                Border = BoxBorder.Rounded
            };

            if (showHelp)
            {
                var helpText =
                    "[bold underline]Keyboard Controls[/]\n\n" +
                    "  [green]Space[/]       Play / Pause\n" +
                    "  [green]S[/]           Stop playback\n" +
                    "  [green]N / P[/]       Next / Previous track\n" +
                    "  [green]↑ / ↓[/]       Volume up / down\n" +
                    "  [green]← / →[/]       Seek -5s / +5s\n" +
                    "  [green]Shift + ←→[/]  Seek -30s / +30s\n" +
                    "  [green]R[/]           Toggle repeat (None → All → One)\n" +
                    "  [green]M[/]           Toggle shuffle\n" +
                    "  [green]? / H[/]      Toggle this help screen\n" +
                    "  [green]Q[/]           Quit application";

                var helpPanel = new Panel(helpText)
                {
                    Header = new PanelHeader("Help"),
                    Border = BoxBorder.Double,
                    Padding = new Spectre.Console.Padding(2, 1, 2, 1)
                };

                var overlay = new Layout("Root")
                    .SplitColumns(
                        new Layout("Main").Size(65),
                        new Layout("Side"));

                overlay["Main"].Update(helpPanel);
                overlay["Side"].Update(nowPlaying);

                ctx.UpdateTarget(overlay);
            }
            else
            {
                var layout = new Layout("Root")
                    .SplitRows(
                        new Layout("Player").Size(10),
                        new Layout("Playlist"),
                        new Layout("Controls").Size(5));

                layout["Player"].Update(nowPlaying);
                layout["Playlist"].Update(playlistPanel);
                layout["Controls"].Update(controls);

                ctx.UpdateTarget(layout);
            }

            Thread.Sleep(100);
        }
    });

AnsiConsole.MarkupLine("[grey]Playback ended. Goodbye![/]");