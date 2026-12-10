using Microsoft.UI.Xaml.Media.Animation;

namespace MZikmund.Demos.Demos;

public sealed partial class EasingDemo : UserControl
{
	// Back and Elastic overshoot, so the plot leaves headroom around 0..1.
	private const double PlotMin = -0.5;
	private const double PlotMax = 1.5;
	private const double MarkerSize = 14;
	private const int Samples = 80;

	private static readonly (string Name, Func<EasingFunctionBase?> Create)[] Easings =
	[
		("Linear", () => null),
		("SineEase", () => new SineEase()),
		("QuadraticEase", () => new QuadraticEase()),
		("CubicEase", () => new CubicEase()),
		("QuinticEase", () => new QuinticEase()),
		("ExponentialEase", () => new ExponentialEase { Exponent = 6 }),
		("CircleEase", () => new CircleEase()),
		("BackEase", () => new BackEase { Amplitude = 0.5 }),
		("BounceEase", () => new BounceEase { Bounces = 3, Bounciness = 2 }),
		("ElasticEase", () => new ElasticEase { Oscillations = 3, Springiness = 4 }),
	];

	private Storyboard? _storyboard;
	private bool _played;

	public EasingDemo()
	{
		InitializeComponent();
		foreach (var easing in Easings)
		{
			EasingChoice.Items.Add(easing.Name);
		}

		EasingChoice.SelectedIndex = 7;
		Canvas.SetTop(ZeroLine, ToY(0));
		Canvas.SetTop(OneLine, ToY(1));
	}

	private EasingFunctionBase? CreateEasing()
	{
		var easing = Easings[Math.Max(EasingChoice.SelectedIndex, 0)].Create();
		if (easing is not null)
		{
			easing.EasingMode = ModeChoice.SelectedItem is string mode ? Enum.Parse<EasingMode>(mode) : EasingMode.EaseOut;
		}

		return easing;
	}

	private void OnOptionChanged(object sender, SelectionChangedEventArgs e)
	{
		if (Curve is null || ModeChoice is null)
		{
			return;
		}

		var easing = CreateEasing();
		PointCollection points = new();
		for (var i = 0; i <= Samples; i++)
		{
			var t = (double)i / Samples;
			points.Add(new Windows.Foundation.Point(t * Plot.Width, ToY(easing?.Ease(t) ?? t)));
		}

		Curve.Points = points;
		ModeChoice.IsEnabled = easing is not null;
		Snippet.Text = easing is null
			? "<DoubleAnimation /> without an EasingFunction"
			: $"<{Easings[EasingChoice.SelectedIndex].Name} EasingMode=\"{easing.EasingMode}\" />";

		if (_played)
		{
			Play();
		}
	}

	// The ball's travel depends on the track width, so a resize replays with the new distance.
	private void OnTrackSizeChanged(object sender, SizeChangedEventArgs e)
	{
		if (e.NewSize.Width > 0 && e.NewSize.Width != e.PreviousSize.Width)
		{
			_played = true;
			Play();
		}
	}

	private void OnPlay(object sender, RoutedEventArgs e) => Play();

	private void OnLoopToggled(object sender, RoutedEventArgs e) => Play();

	private void Play()
	{
		_storyboard?.Stop();

		Duration duration = new(TimeSpan.FromMilliseconds(DurationSlider.Value));
		Storyboard storyboard = new()
		{
			RepeatBehavior = LoopSwitch.IsOn ? RepeatBehavior.Forever : new RepeatBehavior(1),
		};

		Add(storyboard, BallTransform, "X", 0, Math.Max(Track.ActualWidth - Ball.Width, 0), duration, CreateEasing());
		Add(storyboard, MarkerTransform, "X", -MarkerSize / 2, Plot.Width - MarkerSize / 2, duration, null);
		Add(storyboard, MarkerTransform, "Y", ToY(0) - MarkerSize / 2, ToY(1) - MarkerSize / 2, duration, CreateEasing());
		Marker.Opacity = 1;

		_storyboard = storyboard;
		storyboard.Begin();
	}

	private static void Add(Storyboard storyboard, DependencyObject target, string property, double from, double to, Duration duration, EasingFunctionBase? easing)
	{
		DoubleAnimation animation = new()
		{
			From = from,
			To = to,
			Duration = duration,
			EasingFunction = easing,
		};
		Storyboard.SetTarget(animation, target);
		Storyboard.SetTargetProperty(animation, property);
		storyboard.Children.Add(animation);
	}

	private double ToY(double value) => Plot.Height - ((value - PlotMin) / (PlotMax - PlotMin) * Plot.Height);
}
