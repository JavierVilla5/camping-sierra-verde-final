using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CampingSierraVerde.Modelo;

namespace CampingSierraVerde.Controles
{
    /// <summary>Plano del camping con la ocupación de cada alojamiento en una fecha (RF-13).</summary>
    public partial class PlanoCamping : UserControl
    {
        // Huecos del plano: primero los de arriba del camino y después los de abajo
        private static readonly Point[] HuecosParcelas = CrearHuecos();
        private static readonly Point[] HuecosBungalows =
        {
            new Point(10, 235), new Point(80, 235), new Point(10, 283), new Point(80, 283),
            new Point(10, 331), new Point(80, 331)
        };

        private readonly CultureInfo espanol = CultureInfo.GetCultureInfo("es-ES");
        private DatosCamping datos;
        private Alojamiento elegido;
        private bool cargando;

        /// <summary>Se pide reservar un alojamiento a partir de una fecha.</summary>
        public event Action<Alojamiento, DateTime> ReservaPedida;
        public event Action<Alojamiento> FichaPedida;
        /// <summary>Se pide cambiar el estado actual; quien escucha decide si se aplica.</summary>
        public event Action<Alojamiento, EstadoAlojamiento> EstadoPedido;

        public PlanoCamping()
        {
            InitializeComponent();
            cargando = true;
            foreach (string tipo in new[] { "Todos", "Parcelas", "Bungalows" }) cbTipo.Items.Add(tipo);
            cbTipo.SelectedIndex = 0;
            foreach (EstadoAlojamiento e in Enum.GetValues(typeof(EstadoAlojamiento)))
            {
                cbEstado.Items.Add(e.ATexto());
                pnlLeyenda.Children.Add(Leyenda(e));
            }
            cargando = false;
        }

        private static Point[] CrearHuecos()
        {
            var huecos = new List<Point>();
            // Primero dos filas de cuatro y después se completan hacia la derecha
            foreach (int y in new[] { 78, 140 })
                for (int i = 0; i < 4; i++) huecos.Add(new Point(170 + i * 66, y));
            foreach (int y in new[] { 78, 140 })
                for (int i = 4; i < 7; i++) huecos.Add(new Point(170 + i * 66, y));
            for (int i = 0; i < 7; i++) huecos.Add(new Point(165 + i * 66, 235));
            return huecos.ToArray();
        }

        public void Mostrar(DatosCamping datosCamping)
        {
            if (datos == null)
            {
                cargando = true;
                dpFecha.SelectedDate = datosCamping.Hoy;
                cargando = false;
            }
            datos = datosCamping;
            if (elegido == null || !datos.Alojamientos.Contains(elegido))
                elegido = datos.Alojamientos.OrderBy(a => a is Bungalow).ThenBy(a => a.Codigo).FirstOrDefault();
            Dibujar();
        }

        private DateTime Fecha
        {
            get { return (dpFecha.SelectedDate ?? datos.Hoy).Date; }
        }

        // Estancia que ocupa el alojamiento la noche de la fecha elegida
        private Reserva ReservaDe(Alojamiento a)
        {
            return datos.Reservas.FirstOrDefault(r => r.Alojamiento == a && r.Estado != EstadoReserva.Cancelada &&
                                                      // En el pasado las estancias terminadas sí ocuparon el sitio
                                                      (r.Estado != EstadoReserva.Finalizada || Fecha < datos.Hoy.Date) &&
                                                      r.FechaEntrada.Date <= Fecha && r.FechaSalida.Date > Fecha);
        }

        // Hoy manda el estado actual; en otras fechas, las reservas (una reparación se mantiene)
        private EstadoAlojamiento EstadoEn(Alojamiento a)
        {
            // Una reparación se arrastra hacia el futuro, no hacia el pasado
            if (Fecha == datos.Hoy.Date || (a.Estado == EstadoAlojamiento.EnReparacion && Fecha > datos.Hoy.Date))
                return a.Estado;
            return ReservaDe(a) != null ? EstadoAlojamiento.Ocupado : EstadoAlojamiento.Libre;
        }

        private string Ocupacion(Alojamiento a)
        {
            EstadoAlojamiento estado = EstadoEn(a);
            Reserva r = ReservaDe(a);
            if (estado == EstadoAlojamiento.Ocupado && r != null)
                return "Ocupado hasta el " + r.FechaSalida.ToString("dd/MM") + " (" + r.Titular + ")";
            return estado.ATexto();
        }

        private bool Cumple(Alojamiento a)
        {
            if (cbTipo.SelectedIndex == 1 && !(a is Parcela)) return false;
            if (cbTipo.SelectedIndex == 2 && !(a is Bungalow)) return false;
            if (chkLibres.IsChecked == true && EstadoEn(a) != EstadoAlojamiento.Libre) return false;
            string texto = txtBuscar.Text.Trim();
            return texto.Length == 0 || a.Codigo.IndexOf(texto, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        // =====================================================================
        // Dibujo
        // =====================================================================

        private void Dibujar()
        {
            if (datos == null) return;
            lienzo.Children.Clear();
            int sinSitio = Colocar(datos.Alojamientos.Where(a => a is Parcela), HuecosParcelas, 58, 50) +
                           Colocar(datos.Alojamientos.Where(a => a is Bungalow), HuecosBungalows, 64, 42);

            int libres = datos.Alojamientos.Count(a => EstadoEn(a) == EstadoAlojamiento.Libre);
            lblRecuento.Text = datos.Alojamientos.Count(a => a is Parcela) + " parcelas y " +
                               datos.Alojamientos.Count(a => a is Bungalow) + " bungalows · " + libres + " libres el " +
                               Fecha.ToString("d 'de' MMMM", espanol) +
                               (sinSitio > 0 ? " · " + sinSitio + " sin sitio en el plano: están en el listado" : "");
            if (!datos.Alojamientos.Any(Cumple))
                lblRecuento.Text = "✖ Ningún alojamiento cumple la búsqueda. Cambia el tipo, el código o «Solo libres».";
            MostrarFicha();
        }

        private int Colocar(IEnumerable<Alojamiento> alojamientos, Point[] huecos, double ancho, double alto)
        {
            List<Alojamiento> lista = alojamientos.OrderBy(a => a.Codigo.Length).ThenBy(a => a.Codigo).ToList();
            for (int i = 0; i < lista.Count && i < huecos.Length; i++)
            {
                Button boton = Casilla(lista[i], ancho, alto);
                Canvas.SetLeft(boton, huecos[i].X);
                Canvas.SetTop(boton, huecos[i].Y);
                lienzo.Children.Add(boton);
            }
            return Math.Max(0, lista.Count - huecos.Length);
        }

        private static void Aspecto(EstadoAlojamiento estado, out string icono, out string fondo, out Brush texto)
        {
            texto = Brushes.White;
            switch (estado)
            {
                case EstadoAlojamiento.Ocupado: icono = "\uE77B"; fondo = "BrushOcupado"; break;
                case EstadoAlojamiento.EnReparacion: icono = "\uE90F"; fondo = "BrushReparacion"; texto = Brushes.Black; break;
                case EstadoAlojamiento.PendienteLimpieza: icono = "\uE823"; fondo = "BrushAdvertencia"; texto = Brushes.Black; break;
                default: icono = "\uE73E"; fondo = "BrushPrincipal"; break;
            }
        }

        private static TextBlock Icono(string icono)
        {
            return new TextBlock { Text = icono, FontFamily = new FontFamily("Segoe MDL2 Assets") };
        }

        private Button Casilla(Alojamiento a, double ancho, double alto)
        {
            string icono, fondo;
            Brush color;
            Aspecto(EstadoEn(a), out icono, out fondo, out color);

            var contenido = new StackPanel();
            contenido.Children.Add(new TextBlock { Text = a.Codigo, FontWeight = FontWeights.Bold,
                                                   HorizontalAlignment = HorizontalAlignment.Center });
            TextBlock marca = Icono(icono);
            marca.HorizontalAlignment = HorizontalAlignment.Center;
            contenido.Children.Add(marca);

            string detalle = a.Codigo + " · " + a.Categoria + " · " + Ocupacion(a);
            var boton = new Button
            {
                Width = ancho,
                Height = alto,
                Margin = new Thickness(0),
                MinHeight = 0,
                Padding = new Thickness(0),
                Foreground = color,
                BorderThickness = new Thickness(a == elegido ? 4 : 1),
                Template = (ControlTemplate)FindResource("PlantillaBotonColor"),
                Content = contenido,
                Opacity = Cumple(a) ? 1 : 0.2,   // se atenúa en vez de ocultar: no se pierde la referencia del sitio
                ToolTip = detalle
            };
            TextElement.SetForeground(boton, color);
            boton.SetResourceReference(Control.BackgroundProperty, fondo);
            boton.SetResourceReference(Control.BorderBrushProperty, a == elegido ? "BrushTexto" : "BrushTextoTenue");
            AutomationProperties.SetAutomationId(boton, "plano_" + a.Codigo);
            AutomationProperties.SetName(boton, detalle);
            boton.Click += (s, e) => Elegir(a);
            boton.MouseDoubleClick += (s, e) => PedirReserva();
            return boton;
        }

        private static StackPanel Leyenda(EstadoAlojamiento estado)
        {
            string icono, fondo;
            Brush color;
            Aspecto(estado, out icono, out fondo, out color);

            var panel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 14, 0) };
            TextBlock marca = Icono(icono);
            marca.Foreground = color;
            marca.HorizontalAlignment = HorizontalAlignment.Center;
            marca.VerticalAlignment = VerticalAlignment.Center;
            var cuadro = new Border { Width = 22, Height = 18, CornerRadius = new CornerRadius(3),
                                      Margin = new Thickness(0, 0, 5, 0), Child = marca };
            cuadro.SetResourceReference(Border.BackgroundProperty, fondo);
            panel.Children.Add(cuadro);
            panel.Children.Add(new TextBlock { Text = estado.ATexto(), VerticalAlignment = VerticalAlignment.Center });
            return panel;
        }

        // =====================================================================
        // Ficha y acciones
        // =====================================================================

        // Se mantienen los botones del plano (para que el doble clic llegue): solo cambia el borde
        private void Elegir(Alojamiento a)
        {
            elegido = a;
            foreach (Button b in lienzo.Children.OfType<Button>())
            {
                bool este = AutomationProperties.GetAutomationId(b) == "plano_" + a.Codigo;
                b.BorderThickness = new Thickness(este ? 4 : 1);
                b.SetResourceReference(Control.BorderBrushProperty, este ? "BrushTexto" : "BrushTextoTenue");
            }
            MostrarFicha();
        }

        private void MostrarFicha()
        {
            pnlFicha.IsEnabled = elegido != null;
            if (elegido == null) return;
            cargando = true;

            bool hoy = Fecha == datos.Hoy.Date;
            // «Bungalow B2 · 4 plazas», sin repetir la palabra de la categoría
            lblNombre.Text = elegido.Nombre + " · " + elegido.CategoriaCorta;
            lblEstadoDia.Text = Ocupacion(elegido) + (hoy ? " hoy" : " el " + Fecha.ToString("dd/MM"));
            // Hoy se ve el estado real: si todavía no han llegado los clientes, se avisa
            Reserva llegada = hoy && elegido.Estado != EstadoAlojamiento.Ocupado ? ReservaDe(elegido) : null;
            if (llegada != null && llegada.Estado != EstadoReserva.EnCurso)
                lblEstadoDia.Text += " · llegada a las " + llegada.HoraLlegada + " (" + llegada.Titular + ")";

            var bungalow = elegido as Bungalow;
            bool hayFoto = bungalow != null && bungalow.Fotos.Count > 0;
            imgFoto.Source = hayFoto ? new BitmapImage(bungalow.Fotos[0]) : null;
            imgFoto.Visibility = hayFoto ? Visibility.Visible : Visibility.Collapsed;

            Temporada temporada = DatosCamping.TemporadaDe(Fecha);
            decimal? precio = datos.PrecioNoche(elegido.Categoria, temporada);
            lblDatos.Text = "Tamaño: " + elegido.Tamanio + " m²\n" +
                            "Capacidad: " + elegido.CapacidadMaxima + " personas\n" +
                            "Ubicación: " + elegido.Ubicacion + "\n" +
                            "Precio: " + (precio.HasValue ? precio.Value.ToString("0.##", espanol) + " €/noche" : "sin tarifa") +
                            " (temporada " + temporada.ATexto().ToLower() + ")\n" +
                            (bungalow != null ? "Equipamiento: " + bungalow.EquipamientoTexto
                                              : "Servicios: " + ((Parcela)elegido).ServiciosTexto);

            cbEstado.SelectedIndex = (int)elegido.Estado;
            cbEstado.IsEnabled = hoy;
            btnReservar.IsEnabled = Fecha >= datos.Hoy.Date;
            cargando = false;
        }

        private void Filtro_Cambiado(object sender, RoutedEventArgs e)
        {
            if (!cargando) Dibujar();
        }

        private void PedirReserva()
        {
            if (elegido != null && Fecha >= datos.Hoy.Date) ReservaPedida?.Invoke(elegido, Fecha);
        }

        private void btnReservar_Click(object sender, RoutedEventArgs e)
        {
            PedirReserva();
        }

        private void btnFicha_Click(object sender, RoutedEventArgs e)
        {
            if (elegido != null) FichaPedida?.Invoke(elegido);
        }

        private void cbEstado_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cargando || elegido == null || cbEstado.SelectedIndex < 0) return;
            var nuevo = (EstadoAlojamiento)cbEstado.SelectedIndex;
            if (nuevo == elegido.Estado) return;
            EstadoPedido?.Invoke(elegido, nuevo);
            Dibujar();
        }
    }
}
