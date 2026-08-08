using Console_Audio_Player.Models;
using Console_Audio_Player.Services;
using Spectre.Console;
using Color = Spectre.Console.Color;
using Panel = Spectre.Console.Panel;

using var player = new AudioPlayer();

string DefaultFolder = Environment.GetFolderPath(Environment.SpecialFolder.MyMusic); 
AnsiConsole.Clear(); 

AnsiConsole.Write(new FigletText("Sherlock Player").Color(Color.Cyan1)); 
AnsiConsole.MarkupLine($"[grey]Default music folder:[/] [green]{DefaultFolder}[/] "); 

var choice = AnsiConsole.Prompt(
    new SelectionPrompt<string>()
    .Title("\nSelect [green]music source[/]:")
    .AddChoices("Use default folder", "Choose another folder")); 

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

Console.WriteLine("");
AnsiConsole.MarkupLine($"[green]Using:[/] {folder}");

List<Track> tracks = FileScanner.Scan(folder);

if (tracks.Count == 0)
{
    AnsiConsole.MarkupLine("[red]No audio files found.[/]");
    return;
}

var selected = AnsiConsole.Prompt(
    new SelectionPrompt<Track>()
        .Title("Choose a [green]track[/]:")
        .PageSize(10)
        .AddChoices(tracks));
int currentIndex = tracks.IndexOf(selected);
void PlayTrack(int index) 
{ 
    if (index < 0 || index >= tracks.Count) return; 
    currentIndex = index; 
    selected = tracks[currentIndex]; 
    player.Play(selected.Path); 
}
PlayTrack(currentIndex);


var controls = new Panel(
    Align.Center(
        new Markup(
            "[black on green] Space [/] Play/Pause   " +
            "[black on red] S [/] Stop   " +
            "[black on blue] N [/] Next   " +
            "[black on blue] P [/] Previous   " +
            "[black on grey] Q [/] Quit")))
{
    Header = new PanelHeader("Controls"),
    Border = BoxBorder.Rounded
};

bool running = true;
bool manualStop = false;
player.PlaybackStopped += (_, _) => 
{
    if (manualStop) 
    { 
        manualStop = false;
        return; 
    }
    if (!running) return; 
    if (currentIndex < tracks.Count - 1) 
        PlayTrack(currentIndex + 1); 
    else running = false;
};

// Keyboard listener (non-blocking)
_ = Task.Run(() => 
{ 
    while (running) 
    { 
        var key = Console.ReadKey(true).Key; 
        switch (key) 
        { 
            case ConsoleKey.Spacebar: 
                player.TogglePause(); 
                break; 
            case ConsoleKey.S:
                manualStop = true;
                player.Stop(); 
                break; 
            case ConsoleKey.N: 
                if (currentIndex < tracks.Count - 1) 
                    PlayTrack(currentIndex + 1); 
                break; 
            case ConsoleKey.P: 
                if (currentIndex > 0) 
                    PlayTrack(currentIndex - 1); 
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
        var rnd = new Random();

        while (running && !player.IsStopped)
        {
            var current = player.CurrentTime;
            var total = player.TotalTime;

            double percent = total.TotalSeconds > 0
                ? current.TotalSeconds / total.TotalSeconds
                : 0;

            int width = 36;
            int filled = (int)(percent * width);

            string bar = new string('█', filled) + new string('░', width - filled);

            int bars = 24; 
            int maxHeight = 8; 
            float level = Math.Clamp(player.Level * 4f, 0f, 1f); 
            var heights = Enumerable.Range(0, bars).Select(i => 
            {
                // Shape the bars so the center is slightly stronger
                float center = 1f - MathF.Abs(i - bars / 2f) / (bars / 2f); 
                float value = level * (0.6f + center * 0.4f); 
                return Math.Max(1, (int)(value * maxHeight)); 
            }) .ToArray(); 
            string visualizer = string.Join(" ", heights.Select(h => new string('█', h)));

                current.ToString(@"mm\:ss");  
            total.ToString(@"mm\:ss");

            var nowPlaying = new Panel(
                $"🎵 [bold yellow]{Markup.Escape(selected.Name)}[/] " + 
                $"[green]{current.ToString(@"mm\:ss")}[/] / [blue]{total.ToString(@"mm\:ss")}[/] " + 
                $"[green]{bar}[/] [white]{percent:P0}[/] " + 
                $"[green]{visualizer}[/]") 
            { 
                Header = new PanelHeader("Now Playing"), 
                Border = BoxBorder.Double 
            };

            var layout = new Layout("Root")
                .SplitRows(
                    new Layout("Player"),
                    new Layout("Controls").Size(5));

            layout["Player"].Update(nowPlaying);
            layout["Controls"].Update(controls);

            ctx.UpdateTarget(layout);

            Thread.Sleep(120);
        }
    });

AnsiConsole.MarkupLine("[grey]Playback ended.[/]");