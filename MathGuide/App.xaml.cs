namespace MathGuide
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            return new Window(new AppShell()) { Title = "MathGuide", MinimumWidth = 360, MinimumHeight = 560 };
        }
    }
}
