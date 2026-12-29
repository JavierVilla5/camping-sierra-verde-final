using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using CampingSierraVerde.Modelo;

namespace CampingSierraVerde.Controles
{
    /// <summary>
    /// Cuadrícula de ocupación de una semana (RF-19). Pulsar una barra abre la reserva y pulsar un
    /// hueco pide una reserva nueva para ese alojamiento y ese día.
    /// </summary>
    public partial class PlanningSemanal : UserControl
    {
        private const double AnchoNombres = 130;
        private const double AltoFila = 32;

        private readonly CultureInfo espanol = CultureInfo.GetCultureInfo("es-ES");
        private DatosCamping datos;
        private IList<Alojamiento> alojamientos;
        private DateTime lunes;

        public event Action<Reserva> ReservaElegida;
        public event Action<Alojamiento, DateTime> HuecoElegido;

        public PlanningSemanal()
        {
            InitializeComponent();
            gridCabecera.Margin = new Thickness(0, 0, SystemParameters.VerticalScrollBarWidth, 0);
            foreach (EstadoReserva estado in new[] { EstadoReserva.Confirmada, EstadoReserva.PendienteDePago,
                                                     EstadoReserva.EnCurso, EstadoReserva.Finalizada })
                pnlLeyenda.Children.Add(Leyenda(estado));
            pnlLeyenda.Children.Add(new TextBlock
            {
                Text = "Pulsa una barra para ver la reserva o un hueco para reservar.",
                Margin = new Thickness(8, 2, 0, 0)
            });
        }

        /// <summary>Muestra los alojamientos indicados en la semana actual del control.</summary>
        public void Mostrar(DatosCamping datosCamping, IList<Alojamiento> lista)
        {
            if (datos == null) lunes = LunesDe(datosCamping.Hoy);
            datos = datosCamping;
            alojamientos = lista;
            Dibujar();
        }

        private static DateTime LunesDe(DateTime dia)
        {
            return dia.Date.AddDays(-(((int)dia.DayOfWeek + 6) % 7));
        }

        private void btnAnterior_Click(object sender, RoutedEventArgs e) { Cambiar(lunes.AddDays(-7)); }
        private void btnSiguiente_Click(object sender, RoutedEventArgs e) { Cambiar(lunes.AddDays(7)); }
        private void btnHoy_Click(object sender, RoutedEventArgs e) { Cambiar(LunesDe(datos.Hoy)); }

        private void Cambiar(DateTime nuevoLunes)
        {
            lunes = nuevoLunes;
            Dibujar();
        }

        // =====================================================================
        // Dibujo
        // =====================================================================

        private void Dibujar()
        {
            if (datos == null) return;
            DateTime domingo = lunes.AddDays(6);
            lblSemana.Text = "Semana del " + lunes.ToString("d 'de' MMMM", espanol) + " al " +
                             domingo.ToString("d 'de' MMMM", espanol);
            DibujarCabecera();
            DibujarFilas();
        }

        private static void PonerColumnas(Grid grid)
        {
            grid.Children.Clear();
            grid.ColumnDefinitions.Clear();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(AnchoNombres) });
            for (int d = 0; d < 7; d++)
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        }

        private void DibujarCabecera()
        {
            PonerColumnas(gridCabecera);
            Colocar(gridCabecera, Celda("Alojamiento", true, "BrushFondoMenu"), 0, 0, 1);
            for (int d = 0; d < 7; d++)
            {
                DateTime dia = lunes.AddDays(d);
                bool hoy = dia == datos.Hoy.Date;
                string texto = dia.ToString("ddd d", espanol) + (hoy ? " · hoy" : "");
                Colocar(gridCabecera, Celda(texto, true, hoy ? "BrushInformacion" : "BrushFondoMenu"), 0, d + 1, 1);
            }
        }

        private void DibujarFilas()
        {
            PonerColumnas(gridFilas);
            gridFilas.RowDefinitions.Clear();

            for (int fila = 0; fila < alojamientos.Count; fila++)
            {
                Alojamiento a = alojamientos[fila];
                gridFilas.RowDefinitions.Add(new RowDefinition { Height = new GridLength(AltoFila) });
                string fondo = fila % 2 == 0 ? "BrushSuperficie" : "BrushFilaAlterna";
                Colocar(gridFilas, Celda(a.Nombre, false, fondo), fila, 0, 1);

                List<Reserva> reservas = datos.Reservas
                    .Where(r => r.Alojamiento == a && r.Estado != EstadoReserva.Cancelada)
                    .ToList();

                for (int d = 0; d < 7; d++)
                {
                    DateTime dia = lunes.AddDays(d);
                    Colocar(gridFilas, Celda("", false, fondo), fila, d + 1, 1);
                    bool ocupado = reservas.Any(r => r.FechaEntrada.Date <= dia && r.FechaSalida.Date > dia);
                    // No se puede reservar en el pasado: esos huecos no son pulsables
                    if (!ocupado && dia >= datos.Hoy.Date)
                        Colocar(gridFilas, Hueco(a, dia), fila, d + 1, 1);
                }

                // La barra ocupa las noches de la estancia que caen dentro de la semana
                foreach (Reserva r in reservas)
                {
                    int desde = (r.FechaEntrada.Date - lunes).Days;
                    int hasta = (r.FechaSalida.Date - lunes).Days;
                    int primera = Math.Max(0, desde);
                    int noches = Math.Min(7, hasta) - primera;
                    if (noches > 0)
                        Colocar(gridFilas, Barra(r, desde < 0, hasta > 7, noches == 1), fila, primera + 1, noches);
                }
            }
        }

        private static void Colocar(Grid grid, UIElement elemento, int fila, int columna, int ancho)
        {
            Grid.SetRow(elemento, fila);
            Grid.SetColumn(elemento, columna);
            Grid.SetColumnSpan(elemento, ancho);
            grid.Children.Add(elemento);
        }

        private static Border Celda(string texto, bool negrita, string fondo)
        {
            var celda = new Border
            {
                BorderThickness = new Thickness(0, 0, 1, 1),
                MinHeight = AltoFila,
                Child = new TextBlock
                {
                    Text = texto,
                    Margin = new Thickness(6, 0, 2, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    FontWeight = negrita ? FontWeights.SemiBold : FontWeights.Normal,
                    TextTrimming = TextTrimming.CharacterEllipsis
                }
            };
            celda.SetResourceReference(Border.BackgroundProperty, fondo);
            celda.SetResourceReference(Border.BorderBrushProperty, "BrushLineaTabla");
            return celda;
        }

        private Button Hueco(Alojamiento a, DateTime dia)
        {
            string texto = "Reservar " + a.Nombre + " el " + dia.ToString("dddd d 'de' MMMM", espanol);
            var boton = new Button
            {
                Margin = new Thickness(1),
                MinHeight = 0,
                Padding = new Thickness(0),
                Background = Brushes.Transparent,
                BorderBrush = Brushes.Transparent,
                BorderThickness = new Thickness(2),
                Template = (ControlTemplate)FindResource("PlantillaBotonColor"),
                ToolTip = texto
            };
            AutomationProperties.SetName(boton, texto);
            boton.Click += (s, e) => HuecoElegido?.Invoke(a, dia);
            // Al pasar el ratón o llegar con el teclado se ve que el hueco se puede pulsar
            RoutedEventHandler marcar = (s, e) =>
            {
                boton.Content = "+ Reservar";
                boton.SetResourceReference(Control.BackgroundProperty, "BrushInformacion");
                boton.SetResourceReference(Control.ForegroundProperty, "BrushTexto");
            };
            RoutedEventHandler quitar = (s, e) =>
            {
                if (boton.IsKeyboardFocused || boton.IsMouseOver) return;
                boton.Content = null;
                boton.Background = Brushes.Transparent;
            };
            boton.MouseEnter += (s, e) => marcar(s, e);
            boton.MouseLeave += (s, e) => quitar(s, e);
            boton.GotKeyboardFocus += (s, e) => marcar(s, e);
            boton.LostKeyboardFocus += (s, e) => quitar(s, e);
            return boton;
        }

        // El estado se distingue por color, icono y texto en la leyenda (el color nunca va solo, RNF-05)
        private static void Aspecto(EstadoReserva estado, out string icono, out string fondo, out Brush texto)
        {
            texto = Brushes.White;
            switch (estado)
            {
                case EstadoReserva.PendienteDePago: icono = "\uE823"; fondo = "BrushAdvertencia"; texto = Brushes.Black; break;
                case EstadoReserva.EnCurso: icono = "\uE77B"; fondo = "BrushCorporativo"; break;
                case EstadoReserva.Finalizada: icono = "\uE7C1"; fondo = "BrushOcupado"; break;
                default: icono = "\uE73E"; fondo = "BrushPrincipal"; break;
            }
        }

        private static StackPanel Contenido(string icono, string texto, double separacion = 6)
        {
            var panel = new StackPanel { Orientation = Orientation.Horizontal };
            panel.Children.Add(new TextBlock
            {
                Text = icono,
                FontFamily = new FontFamily("Segoe MDL2 Assets"),
                Margin = new Thickness(0, 0, separacion, 0),
                VerticalAlignment = VerticalAlignment.Center
            });
            panel.Children.Add(new TextBlock { Text = texto, VerticalAlignment = VerticalAlignment.Center });
            return panel;
        }

        // En una barra de un solo día no cabe el nombre completo: «Elena», o «Fam. Ortega» en las familias
        private static string NombreCorto(string titular)
        {
            string[] partes = (titular ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (partes.Length < 2) return titular;
            return partes[0] == "Familia" ? "Fam. " + partes[1] : partes[0];
        }

        private Button Barra(Reserva r, bool vieneDeAntes, bool sigueDespues, bool estrecha)
        {
            string icono, fondo;
            Brush colorTexto;
            Aspecto(r.Estado, out icono, out fondo, out colorTexto);

            string nombre = estrecha ? NombreCorto(r.Titular) : r.Titular;
            string texto = (vieneDeAntes ? "◂" + (estrecha ? "" : " ") : "") + nombre + (sigueDespues ? (estrecha ? "" : " ") + "▸" : "");
            string detalle = r.Codigo + " · " + r.Titular + "\n" +
                             r.FechaEntrada.ToString("dd/MM") + " – " + r.FechaSalida.ToString("dd/MM/yyyy") +
                             " (" + r.Noches + (r.Noches == 1 ? " noche" : " noches") + ")\n" + r.EstadoTexto;
            var boton = new Button
            {
                Margin = new Thickness(2, 3, 2, 3),
                MinHeight = 0,
                Padding = new Thickness(estrecha ? 1 : 6, 0, estrecha ? 1 : 6, 0),
                Foreground = colorTexto,
                BorderBrush = Brushes.Transparent,
                BorderThickness = new Thickness(2),
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Template = (ControlTemplate)FindResource("PlantillaBotonColor"),
                Content = Contenido(icono, texto, estrecha ? 3 : 6),
                ClipToBounds = true,
                ToolTip = detalle
            };
            TextElement.SetForeground(boton, colorTexto);
            boton.SetResourceReference(Control.BackgroundProperty, fondo);
            AutomationProperties.SetName(boton, detalle.Replace("\n", ", "));
            boton.Click += (s, e) => ReservaElegida?.Invoke(r);
            return boton;
        }

        private static Border Leyenda(EstadoReserva estado)
        {
            string icono, fondo;
            Brush colorTexto;
            Aspecto(estado, out icono, out fondo, out colorTexto);

            StackPanel contenido = Contenido(icono, estado.ATexto());
            TextElement.SetForeground(contenido, colorTexto);
            var marca = new Border
            {
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(8, 2, 8, 2),
                Margin = new Thickness(0, 0, 8, 0),
                Child = contenido
            };
            marca.SetResourceReference(Border.BackgroundProperty, fondo);
            return marca;
        }
    }
}
