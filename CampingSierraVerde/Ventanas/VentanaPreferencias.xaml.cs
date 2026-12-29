using System;
using System.Windows;

namespace CampingSierraVerde.Ventanas
{
    /// <summary>
    /// Preferencias de la aplicación (RF-06). Nada cambia hasta pulsar Aplicar.
    /// </summary>
    public partial class VentanaPreferencias : Window
    {
        public VentanaPreferencias()
        {
            InitializeComponent();
            KeyDown += (s, e) =>
            {
                if (e.Key == System.Windows.Input.Key.F1) VentanaAyuda.Abrir("preferencias");
            };

            int escala = Array.IndexOf(Preferencias.Escalas, Preferencias.Escala);
            rbNormal.IsChecked = escala == 0;
            rbGrande.IsChecked = escala == 1;
            rbMuyGrande.IsChecked = escala == 2;
            rbClaro.IsChecked = Preferencias.Tema == Tema.Claro;
            rbOscuro.IsChecked = Preferencias.Tema == Tema.Oscuro;
            chkTooltips.IsChecked = Preferencias.Tooltips;
        }

        private void btnAplicar_Click(object sender, RoutedEventArgs e)
        {
            int escala = rbMuyGrande.IsChecked == true ? 2 : rbGrande.IsChecked == true ? 1 : 0;
            Preferencias.Tooltips = chkTooltips.IsChecked == true;
            Preferencias.Aplicar(rbOscuro.IsChecked == true ? Tema.Oscuro : Tema.Claro, Preferencias.Escalas[escala]);
            DialogResult = true;
        }
    }
}
