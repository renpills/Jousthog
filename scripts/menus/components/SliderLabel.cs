using Godot;

namespace Jousthog;

[GlobalClass]
public partial class SliderLabel : Label
{
    [Export] private NodePath _sliderPath = "../HSlider";

    private Slider _slider = null;

    public override void _Ready()
    {
        _slider = GetNode<Slider>(_sliderPath);
        _slider.ValueChanged += UpdateValue;

        UpdateValue(_slider.Value);
    }

    private void UpdateValue(double value)
    {
        Text = Mathf.RoundToInt(value).ToString();
    }

}
