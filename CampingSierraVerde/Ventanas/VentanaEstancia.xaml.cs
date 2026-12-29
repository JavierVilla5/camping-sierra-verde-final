using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using CampingSierraVerde.Modelo;

namespace CampingSierraVerde.Ventanas
{
    /// <summary>
    /// Ventana de check-in o check-out (RF-20). Solo recoge los datos: quien la abre cambia los estados
    /// si se cierra con «Registrar».
    /// </summary>
    public partial class VentanaEstancia : Window
    {
        private readonly bool esSalida;

        /// <summary>En una salida, indica que se han marcado desperfectos.</summary>
        public bool HayDesperfectos
        {
            get { return esSalida && chkSegunda.IsChecked == true; }
        }

        /// <summary>Texto que queda anotado en la reserva.</summary>
        public string Registro { get; private set; }

        /// <summary>Desperfectos anotados en la salida (vacío si no hay).</summary>
        public string Desperfectos
        {
            get { return HayDesperfectos ? txtObservaciones.Text.Trim() : ""; }
        }

        private VentanaEstancia(Reserva r, DatosCamping datos, bool salida, IList<string> avisos)
        {
            InitializeComponent();
            KeyDown += (s, e) =>
            {
                if (e.Key == System.Windows.Input.Key.F1) VentanaAyuda.Abrir(VentanaAyuda.TemaCheckIn);
            };
            esSalida = salida;

            Title = salida ? "Check-out" : "Check-in";
            lblTitulo.Text = salida ? "Registrar salida" : "Registrar llegada";
            var contenido = new System.Windows.Controls.StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
            contenido.Children.Add(new System.Windows.Controls.TextBlock
            {
                Text = "\uE73E", FontFamily = new System.Windows.Media.FontFamily("Segoe MDL2 Assets"),
                Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center
            });
            contenido.Children.Add(new System.Windows.Controls.TextBlock { Text = lblTitulo.Text });
            btnRegistrar.Content = contenido;
            System.Windows.Automation.AutomationProperties.SetName(btnRegistrar, lblTitulo.Text);

            decimal? importe = datos.ImporteEstimado(r);
            lblResumen.Text = r.Codigo + " · " + r.Titular + "\n" +
                              r.AlojamientoNombre + " · " + r.Ocupantes + (r.Ocupantes == 1 ? " persona" : " personas") + "\n" +
                              r.FechaEntrada.ToString("dd/MM") + " – " + r.FechaSalida.ToString("dd/MM/yyyy") + " (" +
                              r.Noches + (r.Noches == 1 ? " noche" : " noches") + ")\n" +
                              "Importe estimado: " + (importe.HasValue
                                  ? importe.Value.ToString("0.##", CultureInfo.GetCultureInfo("es-ES")) + " €" : "sin tarifa");

            lblAvisos.Text = string.Join("\n", avisos);
            pnlAvisos.Visibility = avisos.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

            chkPrimera.Content = salida ? "Llaves devueltas *" : "Documento de identidad comprobado *";
            chkSegunda.Content = salida ? "Hay desperfectos" : "Pago recibido *";
            txtHora.Text = DateTime.Now.ToString("HH:mm");
            Validar();
            Loaded += (s, e) => chkPrimera.Focus();
        }

        /// <summary>Abre la ventana y devuelve null si se cierra sin registrar.</summary>
        public static VentanaEstancia Pedir(Reserva r, DatosCamping datos, bool salida, IList<string> avisos)
        {
            var principal = Application.Current.Windows.OfType<MainWindow>().FirstOrDefault();
            var ventana = new VentanaEstancia(r, datos, salida, avisos) { Owner = principal };
            if (principal != null) principal.Oscurecer(true);
            bool registrar = ventana.ShowDialog() == true;
            if (principal != null) principal.Oscurecer(false);
            return registrar ? ventana : null;
        }

        private void Campo_Cambiado(object sender, RoutedEventArgs e)
        {
            if (btnRegistrar != null && lblFalta != null) Validar();
        }

        // «Registrar» solo se activa con la hora bien escrita y las comprobaciones hechas
        private void Validar()
        {
            if (lblObservaciones == null) return;
            DateTime hora;
            bool horaValida = DateTime.TryParseExact(txtHora.Text.Trim(), "H:mm", CultureInfo.InvariantCulture,
                                                     DateTimeStyles.None, out hora);
            errHora.Visibility = horaValida ? Visibility.Collapsed : Visibility.Visible;
            lblObservaciones.Text = HayDesperfectos ? "Describe los desperfectos *" : "Observaciones (opcional)";

            var falta = new List<string>();
            if (!horaValida) falta.Add("la hora");
            if (chkPrimera.IsChecked != true) falta.Add(esSalida ? "devolver las llaves" : "comprobar el documento");
            if (!esSalida && chkSegunda.IsChecked != true) falta.Add("recibir el pago");
            if (HayDesperfectos && txtObservaciones.Text.Trim().Length == 0) falta.Add("describir los desperfectos");

            btnRegistrar.IsEnabled = falta.Count == 0;
            lblFalta.Text = falta.Count == 0
                ? (esSalida
                    ? "El alojamiento quedará " + (HayDesperfectos ? "«En reparación»." : "«Pendiente de limpieza».")
                    : "La reserva pasará a «En curso» y el alojamiento a «Ocupado».")
                : "Para registrar falta: " + string.Join(", ", falta) + ".";
        }

        private void btnRegistrar_Click(object sender, RoutedEventArgs e)
        {
            string observaciones = txtObservaciones.Text.Trim();
            Registro = (esSalida ? "Salida" : "Llegada") + " registrada el " + DateTime.Now.ToString("dd/MM/yyyy") +
                       " a las " + txtHora.Text.Trim() +
                       (HayDesperfectos ? ". Desperfectos: " + observaciones
                        : observaciones.Length > 0 ? ". " + observaciones : "") + ".";
            Registro = Registro.TrimEnd('.') + ".";
            DialogResult = true;
        }
    }
}
