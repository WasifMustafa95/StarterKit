namespace StarterApp.Common.Widgets;

public partial class IconEntry : ContentView
{
    public static readonly BindableProperty TextProperty =
       BindableProperty.Create(nameof(Text), typeof(string), typeof(IconEntry), string.Empty, BindingMode.TwoWay);

    public static readonly BindableProperty PlaceholderProperty =
        BindableProperty.Create(nameof(Placeholder), typeof(string), typeof(IconEntry), string.Empty);

    public static readonly BindableProperty IconProperty =
        BindableProperty.Create(nameof(Icon), typeof(string), typeof(IconEntry), string.Empty);

    public static readonly BindableProperty IsPasswordProperty =
        BindableProperty.Create(nameof(IsPassword), typeof(bool), typeof(IconEntry), false);

    public static readonly BindableProperty ErrorMessageProperty =
        BindableProperty.Create(nameof(ErrorMessage), typeof(string), typeof(IconEntry), string.Empty);

    public static readonly BindableProperty ReturnTypeProperty =
        BindableProperty.Create(nameof(ReturnType), typeof(ReturnType), typeof(IconEntry), ReturnType.Default);

    public string Text 
    { 
        get => (string)GetValue(TextProperty); 
        set => SetValue(TextProperty, value); 
    }
    public string Placeholder 
    { 
        get => (string)GetValue(PlaceholderProperty); 
        set => SetValue(PlaceholderProperty, value); 
    }
    public string Icon 
    { 
        get => (string)GetValue(IconProperty); 
        set => SetValue(IconProperty, value); 
    }
    public bool IsPassword 
    { 
        get => (bool)GetValue(IsPasswordProperty); 
        set => SetValue(IsPasswordProperty, value); 
    }
    public string ErrorMessage 
    { 
        get => (string)GetValue(ErrorMessageProperty); 
        set => SetValue(ErrorMessageProperty, value);
    }
    public ReturnType ReturnType
    {
        get => (ReturnType)GetValue(ReturnTypeProperty);
        set => SetValue(ReturnTypeProperty, value);
    }
    public IconEntry()
	{
		InitializeComponent();
	}

    private void OnTogglePasswordClicked(object sender, TappedEventArgs e)
    {
        // Toggle the actual visibility
        InternalEntry.IsPassword = !InternalEntry.IsPassword;

        // Toggle the icon glyph (Eye vs Eye-Slash)
        ToggleIcon.Glyph = InternalEntry.IsPassword ? "eye" : "eye-slash";
    }
}