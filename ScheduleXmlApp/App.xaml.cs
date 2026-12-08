namespace ScheduleXmlApp
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            return new Window(new AppShell()) { Title = "Розклад (XML) — Бразняк Є., К-18" };
        }
    }
}