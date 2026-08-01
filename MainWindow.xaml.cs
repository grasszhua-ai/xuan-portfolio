using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using IOPath = System.IO.Path;

namespace DesktopPets;

public partial class MainWindow : Window
{
    private readonly PetConfig config;
    private readonly List<PetActor> pets = [];
    private readonly List<Ellipse> waste = [];
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(33) };
    private readonly Random random = new();
    private DateTime lastTick = DateTime.UtcNow;
    private double relayClock;
    private int leaderIndex = 1;
    private int? chasingIndex;
    private Ellipse? activeWaste;
    private bool paused;

    public MainWindow()
    {
        InitializeComponent();
        config = LoadConfig();
        ConfigureDesktopWindow();
        BuildPets();
        ValidateAnimations();
        timer.Tick += Tick;
        timer.Start();
    }

    private static PetConfig LoadConfig()
    {
        var path = IOPath.Combine(AppContext.BaseDirectory, "pet-config.json");
        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<PetConfig>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
               ?? throw new InvalidDataException("pet-config.json 无法读取。");
    }

    private void ConfigureDesktopWindow()
    {
        Left = SystemParameters.WorkArea.Left;
        Top = SystemParameters.WorkArea.Top;
        Width = SystemParameters.WorkArea.Width;
        Height = SystemParameters.WorkArea.Height;
    }

    private void BuildPets()
    {
        for (var i = 0; i < config.Pets.Count; i++)
        {
            var actor = new PetActor(config.Pets[i], config, i);
            actor.X = 80 + i * (config.PetWidth + 24);
            actor.Y = Height - config.PetHeight - 8;
            actor.Element.MouseLeftButtonDown += (_, e) =>
            {
                if (e.ClickCount > 1) actor.SetAction(PetAction.Idle);
                else BeginDrag(actor, e);
            };
            actor.Element.MouseLeftButtonUp += (_, e) => EndDrag(actor, e);
            actor.Element.MouseMove += (_, e) => Drag(actor, e);
            pets.Add(actor);
            Stage.Children.Add(actor.Element);
        }
    }

    private void ValidateAnimations()
    {
        foreach (var pet in config.Pets)
        foreach (var action in Enum.GetNames<PetAction>())
            if (!pet.Animations.TryGetValue(action, out var frames) || frames.Count == 0)
                Debug.WriteLine($"[素材检查] {pet.Name}/{action}: 未提供帧，使用占位动画。");
    }

    private void Tick(object? sender, EventArgs e)
    {
        var now = DateTime.UtcNow;
        var dt = Math.Min(.1, (now - lastTick).TotalSeconds);
        lastTick = now;
        if (paused) return;

        relayClock += dt;
        if (activeWaste is null && relayClock >= config.RelayIntervalSeconds) StartRelay();

        for (var i = 0; i < pets.Count; i++)
        {
            var pet = pets[i];
            if (pet.IsDragging) continue;
            if (chasingIndex == i && activeWaste is not null) UpdateChaser(pet, dt);
            else UpdateWander(pet, dt);
            pet.AdvanceFrame(dt);
            Canvas.SetLeft(pet.Element, pet.X);
            Canvas.SetTop(pet.Element, pet.Y);
        }
    }

    private void StartRelay()
    {
        if (pets.Count < 2) return;
        relayClock = 0;
        var leader = pets[leaderIndex];
        leader.SetAction(PetAction.Poop);
        activeWaste = new Ellipse { Width = 25, Height = 18, Fill = Brushes.SaddleBrown, Stroke = Brushes.Bisque, StrokeThickness = 2, ToolTip = "接力目标" };
        waste.Add(activeWaste);
        Stage.Children.Add(activeWaste);
        Canvas.SetLeft(activeWaste, Math.Clamp(leader.X - 28, 0, Width - 25));
        Canvas.SetTop(activeWaste, Height - 29);
        chasingIndex = (leaderIndex + 1) % pets.Count;
        pets[chasingIndex.Value].SetAction(PetAction.Chase);
    }

    private void UpdateChaser(PetActor pet, double dt)
    {
        var target = Canvas.GetLeft(activeWaste!);
        var delta = target - pet.X;
        if (Math.Abs(delta) > 14)
        {
            pet.FacingRight = delta > 0;
            pet.X += Math.Sign(delta) * config.ChaseSpeed * dt;
            pet.SetAction(PetAction.Chase);
            return;
        }
        pet.SetAction(PetAction.Eat);
        pet.ActionClock += dt;
        if (pet.ActionClock < config.EatDurationSeconds) return;
        Stage.Children.Remove(activeWaste!);
        waste.Remove(activeWaste!);
        activeWaste = null;
        leaderIndex = chasingIndex!.Value;
        chasingIndex = null;
        relayClock = 0;
        pet.SetAction(PetAction.Idle);
    }

    private void UpdateWander(PetActor pet, double dt)
    {
        if (pet.Action is PetAction.Poop or PetAction.Eat && pet.ActionClock < config.EatDurationSeconds)
        {
            pet.ActionClock += dt;
            return;
        }
        if (random.NextDouble() < config.SleepChance * dt) pet.SetAction(PetAction.Sleep);
        else if (random.NextDouble() < config.IdleChance * dt) pet.SetAction(PetAction.Idle);
        else if (pet.Action is not (PetAction.Sleep or PetAction.Idle) || random.NextDouble() < .35 * dt) pet.SetAction(PetAction.Walk);

        if (pet.Action != PetAction.Walk) return;
        pet.X += (pet.FacingRight ? 1 : -1) * config.WalkSpeed * dt;
        if (pet.X <= 0 || pet.X >= Width - config.PetWidth)
        {
            pet.X = Math.Clamp(pet.X, 0, Width - config.PetWidth);
            pet.FacingRight = !pet.FacingRight;
        }
    }

    private void BeginDrag(PetActor pet, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left) return;
        pet.IsDragging = true;
        pet.DragOffset = e.GetPosition(pet.Element);
        pet.Element.CaptureMouse();
        pet.SetAction(PetAction.Drag);
        e.Handled = true;
    }

    private void Drag(PetActor pet, MouseEventArgs e)
    {
        if (!pet.IsDragging) return;
        var point = e.GetPosition(Stage);
        pet.X = Math.Clamp(point.X - pet.DragOffset.X, 0, Width - config.PetWidth);
        pet.Y = Math.Clamp(point.Y - pet.DragOffset.Y, 0, Height - config.PetHeight);
    }

    private void EndDrag(PetActor pet, MouseButtonEventArgs e)
    {
        pet.IsDragging = false;
        pet.Element.ReleaseMouseCapture();
        pet.Y = Height - config.PetHeight - 8;
        pet.SetAction(PetAction.Idle);
    }

    private void Feed_Click(object sender, RoutedEventArgs e)
    {
        foreach (var pet in pets) pet.ShowLine(config.Lines.Count > 0 ? config.Lines[random.Next(config.Lines.Count)] : "谢谢！");
    }

    private void ForcePoop_Click(object sender, RoutedEventArgs e)
    {
        if (activeWaste is null) StartRelay();
    }

    private void Clean_Click(object sender, RoutedEventArgs e)
    {
        foreach (var item in waste) Stage.Children.Remove(item);
        waste.Clear(); activeWaste = null; chasingIndex = null; relayClock = 0;
    }

    private void Pause_Click(object sender, RoutedEventArgs e)
    {
        paused = !paused;
        PauseItem.Header = paused ? "继续活动" : "暂停活动";
    }

    private void Exit_Click(object sender, RoutedEventArgs e) => Application.Current.Shutdown();
}

internal sealed class PetActor
{
    private readonly PetDefinition definition;
    private readonly PetConfig config;
    private readonly Image image;
    private readonly Border body;
    private readonly TextBlock actionLabel;
    private int frame;
    private double frameClock;

    public Grid Element { get; }
    public PetAction Action { get; private set; } = PetAction.Idle;
    public double ActionClock { get; set; }
    public double X { get; set; }
    public double Y { get; set; }
    public bool FacingRight { get; set; } = true;
    public bool IsDragging { get; set; }
    public Point DragOffset { get; set; }

    public PetActor(PetDefinition definition, PetConfig config, int index)
    {
        this.definition = definition; this.config = config;
        Element = new Grid { Width = config.PetWidth, Height = config.PetHeight, Cursor = Cursors.Hand };
        image = new Image { Stretch = Stretch.Uniform, IsHitTestVisible = false };
        body = new Border { CornerRadius = new CornerRadius(45, 45, 22, 22), Background = (Brush)new BrushConverter().ConvertFromString(definition.Color)!, BorderBrush = Brushes.White, BorderThickness = new Thickness(3), Margin = new Thickness(12, 18, 12, 8) };
        var face = new TextBlock { Text = index == 1 ? "● ᴗ ●\n  我" : $"● ᴗ ●\n {index + 1}", FontSize = 20, TextAlignment = TextAlignment.Center, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center };
        actionLabel = new TextBlock { Background = new SolidColorBrush(Color.FromArgb(190, 25, 25, 32)), Foreground = Brushes.White, Padding = new Thickness(7, 3, 7, 3), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top };
        body.Child = face; Element.Children.Add(body); Element.Children.Add(image); Element.Children.Add(actionLabel);
        SetAction(PetAction.Walk);
    }

    public void SetAction(PetAction action)
    {
        if (Action == action) return;
        Action = action; ActionClock = 0; frame = 0; frameClock = 0;
        actionLabel.Text = action switch { PetAction.Walk => "走路", PetAction.Idle => "待机", PetAction.Sleep => "睡觉 Zzz", PetAction.Drag => "被拖动", PetAction.Poop => "排泄", PetAction.Chase => "追逐", PetAction.Eat => "接力中", _ => action.ToString() };
        RefreshVisual();
    }

    public void AdvanceFrame(double dt)
    {
        frameClock += dt;
        if (frameClock < 1 / Math.Max(1, config.AnimationFps)) return;
        frameClock = 0; frame++; RefreshVisual();
        Element.RenderTransformOrigin = new Point(.5, .5);
        Element.RenderTransform = new ScaleTransform(FacingRight ? 1 : -1, 1);
    }

    public async void ShowLine(string line)
    {
        var old = actionLabel.Text; actionLabel.Text = line;
        await Task.Delay(1800);
        actionLabel.Text = old;
    }

    private void RefreshVisual()
    {
        if (!definition.Animations.TryGetValue(Action.ToString(), out var frames) || frames.Count == 0)
        {
            image.Source = null;
            body.Opacity = .88 + .12 * (frame % 2);
            return;
        }
        var fullPath = IOPath.GetFullPath(IOPath.Combine(AppContext.BaseDirectory, frames[frame % frames.Count]));
        if (!File.Exists(fullPath)) { image.Source = null; return; }
        image.Source = new BitmapImage(new Uri(fullPath, UriKind.Absolute));
        body.Opacity = 0;
    }
}
