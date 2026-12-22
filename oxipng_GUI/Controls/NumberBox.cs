using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace OxipngGui.Controls;

[TemplatePart(Name = IncreasePart, Type = typeof(RepeatButton))]
[TemplatePart(Name = DecreasePart, Type = typeof(RepeatButton))]
public sealed class NumberBox : TextBox
{
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(int),
        typeof(NumberBox),
        new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, (box, _) => ((NumberBox)box).OnValueChanged()));

    public static readonly DependencyProperty MaximumProperty =
        DependencyProperty.Register(nameof(Maximum), typeof(int), typeof(NumberBox), new PropertyMetadata(int.MaxValue));

    private const string IncreasePart = "PART_Increase";
    private const string DecreasePart = "PART_Decrease";

    public NumberBox()
    {
        Text = ValueText;
    }

    public int Value
    {
        get => (int)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public int Maximum
    {
        get => (int)GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    private string ValueText => Value.ToString(CultureInfo.CurrentCulture);

    private int? TypedNumber => int.TryParse(Text, NumberStyles.None, CultureInfo.CurrentCulture, out var number) ? number : null;

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        if (GetTemplateChild(IncreasePart) is RepeatButton increase)
            increase.Click += (_, _) => ChangeBy(1);
        if (GetTemplateChild(DecreasePart) is RepeatButton decrease)
            decrease.Click += (_, _) => ChangeBy(-1);
    }

    protected override void OnPreviewTextInput(TextCompositionEventArgs e)
    {
        e.Handled = !e.Text.All(char.IsDigit);
        base.OnPreviewTextInput(e);
    }

    protected override void OnTextChanged(TextChangedEventArgs e)
    {
        base.OnTextChanged(e);
        if (TypedNumber is { } number)
            SetCurrentValue(ValueProperty, Math.Min(number, Maximum));
    }

    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnLostKeyboardFocus(e);
        Text = ValueText;
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (e.Key is not (Key.Up or Key.Down))
            return;

        ChangeBy(e.Key == Key.Up ? 1 : -1);
        e.Handled = true;
    }

    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        if (IsKeyboardFocused)
        {
            ChangeBy(Math.Sign(e.Delta));
            e.Handled = true;
        }

        base.OnMouseWheel(e);
    }

    private void ChangeBy(int difference) => SetCurrentValue(ValueProperty, Math.Max(0, Math.Min(Maximum, Value + difference)));

    private void OnValueChanged()
    {
        if (TypedNumber == Value)
            return;

        Text = ValueText;
        CaretIndex = Text.Length;
    }
}
