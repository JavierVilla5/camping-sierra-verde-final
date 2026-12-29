using System.Windows;

namespace CampingSierraVerde
{
    /// <summary>
    /// Lógica de interacción para App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            Preferencias.Iniciar();
            base.OnStartup(e);
        }
    }
}
