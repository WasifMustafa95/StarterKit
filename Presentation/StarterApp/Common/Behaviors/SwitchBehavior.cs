using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StarterApp.Common.Behaviors
{
    public class SwitchBehavior : Behavior<ContentPage>
    {
        ContentPage? _attachedPage;
        Grid? _switchGrid;
        Border? _fieldBorder;
        Grid? _loginLayout;
        Grid? _signupLayout;
        Label? _loginLabel;
        Label? _registerLabel;

        // Bindable property to be bound to VM's IsRegister
        public static readonly BindableProperty IsRegisterProperty =
            BindableProperty.Create(
                nameof(IsRegister),
                typeof(bool),
                typeof(SwitchBehavior),
                false,
                defaultBindingMode: BindingMode.OneWay,
                propertyChanged: OnIsRegisterChanged);

        public bool IsRegister
        {
            get => (bool)GetValue(IsRegisterProperty);
            set => SetValue(IsRegisterProperty, value);
        }

        static void OnIsRegisterChanged(BindableObject bindable, object oldValue, object newValue)
        {
            if (bindable is SwitchBehavior behavior && newValue is bool toRegister)
            {
                // If the switchGrid isn't measured yet, ensure position (no animation).
                // Otherwise perform the animated switch on the UI thread.
                if (behavior._switchGrid == null || behavior._switchGrid.Width <= 0 || behavior._fieldBorder == null)
                {
                    _ = behavior.EnsureIndicatorPositionAsync(toRegister);
                }
                else
                {
                    _ = MainThread.InvokeOnMainThreadAsync(() => behavior.HandleSwitchAsync(toRegister));
                }
            }
        }

        protected override void OnAttachedTo(ContentPage bindable)
        {
            base.OnAttachedTo(bindable);
            _attachedPage = bindable;

            // Keep behavior's BindingContext in sync with the page's BindingContext
            BindingContext = bindable.BindingContext;
            bindable.BindingContextChanged += OnAttachedPageBindingContextChanged;

            // grab references (they may exist)
            _switchGrid = bindable.FindByName<Grid>("switchGrid");
            _fieldBorder = bindable.FindByName<Border>("fieldBorder");
            _loginLayout = bindable.FindByName<Grid>("loginLayout");
            _signupLayout = bindable.FindByName<Grid>("signupLayout");
            _loginLabel = bindable.FindByName<Label>("loginLabel");
            _registerLabel = bindable.FindByName<Label>("registerLabel");

            if (_switchGrid != null)
                _switchGrid.SizeChanged += SwitchGrid_SizeChanged;

            // Initialize indicator position from the bound value
            _ = EnsureIndicatorPositionAsync(IsRegister);
        }

        protected override void OnDetachingFrom(ContentPage bindable)
        {
            base.OnDetachingFrom(bindable);
            if (_attachedPage != null)
                _attachedPage.BindingContextChanged -= OnAttachedPageBindingContextChanged;
            if (_switchGrid != null)
                _switchGrid.SizeChanged -= SwitchGrid_SizeChanged;

            // clear local references
            _attachedPage = null;
            BindingContext = null;
        }

        void OnAttachedPageBindingContextChanged(object? sender, EventArgs e)
        {
            // Sync the behavior BindingContext to the page's BindingContext so XAML bindings on the behavior work.
            if (_attachedPage != null)
                BindingContext = _attachedPage.BindingContext;

            // Ensure indicator is set according to current IsRegister value (binding will have updated it).
            _ = EnsureIndicatorPositionAsync(IsRegister);
        }

        void SwitchGrid_SizeChanged(object? sender, EventArgs e)
        {
            // recompute indicator width and placement
            if (_switchGrid == null || _fieldBorder == null)
                return;

            if (_switchGrid.Width <= 0)
                return;

            double colWidth = _switchGrid.Width / 2.0;
            _fieldBorder.WidthRequest = colWidth;

            // Use the bound IsRegister property instead of reflection
            _fieldBorder.TranslationX = IsRegister ? colWidth : 0;
        }

        async Task EnsureIndicatorPositionAsync(bool isRegister)
        {
            // wait until we have measurements
            for (int i = 0; i < 10 && (_switchGrid == null || _switchGrid.Width <= 0); i++)
            {
                await Task.Delay(50);
                _switchGrid ??= _attachedPage?.FindByName<Grid>("switchGrid");
                _fieldBorder ??= _attachedPage?.FindByName<Border>("fieldBorder");
            }

            if (_switchGrid == null || _fieldBorder == null)
                return;

            double colWidth = Math.Max(1, _switchGrid.Width / 2.0);
            _fieldBorder.WidthRequest = colWidth;
            // Set position immediately (no animation)
            _fieldBorder.TranslationX = isRegister ? colWidth : 0;
        }

        async Task HandleSwitchAsync(bool toRegister)
        {
            if (_switchGrid == null || _fieldBorder == null || _loginLayout == null || _signupLayout == null)
                return;

            double colWidth = Math.Max(1, _switchGrid.Width / 2.0);
            _fieldBorder.WidthRequest = colWidth;

            if (toRegister)
            {
                // swap label colors
                SetLabelColors(activeIsRegister: true);

                // move indicator
                await _fieldBorder.TranslateToAsync(colWidth, 0, 280, Easing.CubicInOut);

                // hide login, show signup
                var hideLogin = HideAndFadeOutAsync(_loginLayout);
                _signupLayout.Opacity = 0;
                _signupLayout.IsVisible = true;
                _signupLayout.TranslationY = 20;
                var showSignup = Task.WhenAll(
                    _signupLayout.FadeToAsync(1, 300, Easing.CubicOut),
                    _signupLayout.TranslateToAsync(0, 0, 300, Easing.CubicOut)
                );

                await Task.WhenAll(hideLogin, showSignup);
            }
            else
            {
                SetLabelColors(activeIsRegister: false);
                // move back
                await _fieldBorder.TranslateToAsync(0, 0, 280, Easing.CubicInOut);

                var hideSignup = HideAndFadeOutAsync(_signupLayout);
                _loginLayout.Opacity = 0;
                _loginLayout.IsVisible = true;
                _loginLayout.TranslationY = 20;
                var showLogin = Task.WhenAll(
                    _loginLayout.FadeToAsync(1, 300, Easing.CubicOut),
                    _loginLayout.TranslateToAsync(0, 0, 300, Easing.CubicOut)
                );

                await Task.WhenAll(hideSignup, showLogin);
            }
        }

        async Task HideAndFadeOutAsync(VisualElement element)
        {
            try
            {
                await element.FadeToAsync(0, 200, Easing.CubicOut);
            }
            catch { /* ignore animation exceptions */ }
            element.IsVisible = false;
        }

        void SetLabelColors(bool activeIsRegister)
        {
            if (_attachedPage == null)
                return;

            // attempt to get resources; fallback to Colors directly if not found
            Color active = Color.Parse("#4F46E5");
            Color inactive = Color.Parse("#2B2D42");

            if (_attachedPage.Resources.TryGetValue("ActiveSwipeColor", out var bRes) && bRes is Color b) active = b;
            if (_attachedPage.Resources.TryGetValue("InActiveSwipeColor", out var mRes) && mRes is Color m) inactive = m;

            if (_loginLabel != null)
                _loginLabel.TextColor = activeIsRegister ? inactive : active;
            if (_registerLabel != null)
                _registerLabel.TextColor = activeIsRegister ? active : inactive;
        }
    }
}
