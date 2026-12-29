using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using CampingSierraVerde.Modelo;
using CampingSierraVerde.Ventanas;

namespace CampingSierraVerde.Controles
{
    /// <summary>
    /// Tabla editable de tarifas por categoría y temporada (RF-11). Los cambios no se aplican hasta
    /// pulsar «Guardar tarifas».
    /// </summary>
    public partial class TablaTarifas : UserControl
    {
        private static readonly Temporada[] Temporadas = { Temporada.Baja, Temporada.Media, Temporada.Alta };

        private readonly CultureInfo espanol = CultureInfo.GetCultureInfo("es-ES");
        private readonly Dictionary<TextBox, Tarifa> celdas = new Dictionary<TextBox, Tarifa>();
        private DatosCamping datos;
        private bool cargando;

        /// <summary>Se lanza después de guardar precios nuevos.</summary>
        public event Action Guardadas;

        public TablaTarifas()
        {
            InitializeComponent();
        }

        /// <summary>Indica si hay precios cambiados sin guardar.</summary>
        public bool HayCambios
        {
            get { return celdas.Any(c => c.Key.Text.Trim() != Texto(c.Value.PrecioNoche)); }
        }

        /// <summary>Crea la tabla; si ya está creada, conserva lo que se estuviera editando.</summary>
        public void Mostrar(DatosCamping datosCamping)
        {
            if (datos != null && HayCambios) return;
            datos = datosCamping;
            Construir();
        }

        private string Texto(decimal precio)
        {
            return precio.ToString("0.##", espanol);
        }

        private void Construir()
        {
            cargando = true;
            celdas.Clear();
            gridTarifas.Children.Clear();
            gridTarifas.RowDefinitions.Clear();
            gridTarifas.ColumnDefinitions.Clear();
            gridTarifas.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190) });
            foreach (Temporada t in Temporadas)
                gridTarifas.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(130) });

            Temporada actual = DatosCamping.TemporadaDe(datos.Hoy);
            gridTarifas.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Colocar(Cabecera("Categoría", false), 0, 0);
            string[] meses = { "oct – mar", "abr – jun · sep", "jul – ago" };
            for (int i = 0; i < Temporadas.Length; i++)
                Colocar(Cabecera(Temporadas[i].ATexto() + (Temporadas[i] == actual ? " (hoy)" : "") + "\n" + meses[i],
                                 Temporadas[i] == actual), 0, i + 1);

            int fila = 1;
            foreach (string categoria in datos.Tarifas.Select(t => t.Categoria).Distinct().ToList())
            {
                gridTarifas.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                Colocar(new TextBlock { Text = categoria, VerticalAlignment = VerticalAlignment.Center,
                                        Margin = new Thickness(8, 0, 8, 0), FontWeight = FontWeights.SemiBold }, fila, 0);
                for (int i = 0; i < Temporadas.Length; i++)
                {
                    Tarifa tarifa = datos.Tarifas.FirstOrDefault(t => t.Categoria == categoria && t.Temporada == Temporadas[i]);
                    if (tarifa == null) continue;
                    var caja = new TextBox
                    {
                        Text = Texto(tarifa.PrecioNoche),
                        MaxLength = 7,
                        HorizontalContentAlignment = HorizontalAlignment.Right,
                        MinHeight = 28,
                        ToolTip = categoria + ", temporada " + Temporadas[i].ATexto().ToLower()
                    };
                    AutomationProperties.SetAutomationId(caja, "precio_" + fila + "_" + (i + 1));
                    AutomationProperties.SetName(caja, (string)caja.ToolTip);
                    caja.TextChanged += (s, e) => { if (!cargando) Validar(); };
                    celdas.Add(caja, tarifa);
                    Colocar(caja, fila, i + 1);
                }
                fila++;
            }
            cargando = false;
            Validar();
        }

        private static Border Cabecera(string texto, bool resaltada)
        {
            var borde = new Border
            {
                Padding = new Thickness(8, 4, 8, 4),
                Margin = new Thickness(1, 0, 1, 4),
                Child = new TextBlock { Text = texto, FontWeight = FontWeights.SemiBold }
            };
            borde.SetResourceReference(Border.BackgroundProperty, resaltada ? "BrushInformacion" : "BrushFondoMenu");
            return borde;
        }

        private void Colocar(UIElement elemento, int fila, int columna)
        {
            Grid.SetRow(elemento, fila);
            Grid.SetColumn(elemento, columna);
            gridTarifas.Children.Add(elemento);
        }

        private bool Leer(string texto, out decimal precio)
        {
            texto = texto.Trim().Replace('.', ',');
            return decimal.TryParse(texto, NumberStyles.AllowDecimalPoint, espanol, out precio) &&
                   precio > 0 && decimal.Round(precio, 2) == precio;
        }

        // Marca en rojo los precios no válidos; Guardar solo con cambios y todo correcto
        private bool Validar()
        {
            bool correcto = true;
            foreach (TextBox caja in celdas.Keys)
            {
                decimal precio;
                if (Leer(caja.Text, out precio))
                {
                    caja.ClearValue(BorderBrushProperty);
                    caja.ClearValue(ForegroundProperty);
                }
                else
                {
                    caja.SetResourceReference(BorderBrushProperty, "BrushError");
                    caja.SetResourceReference(ForegroundProperty, "BrushError");
                    correcto = false;
                }
            }
            lblError.Visibility = correcto ? Visibility.Collapsed : Visibility.Visible;
            btnCancelar.IsEnabled = HayCambios;
            btnGuardar.IsEnabled = correcto && HayCambios;
            return correcto;
        }

        /// <summary>Guarda sin preguntar; devuelve false si algún precio no es válido.</summary>
        public bool Guardar()
        {
            if (!Validar()) return false;
            foreach (KeyValuePair<TextBox, Tarifa> c in celdas)
            {
                decimal precio;
                Leer(c.Key.Text, out precio);
                c.Value.PrecioNoche = precio;
            }
            Construir();
            Guardadas?.Invoke();
            return true;
        }

        public void Descartar()
        {
            if (datos != null) Construir();
        }

        private void btnGuardar_Click(object sender, RoutedEventArgs e)
        {
            if (!VentanaDialogo.Preguntar("Guardar tarifas", TipoDialogo.Aviso, "¿Guardar los precios nuevos?",
                    "El importe estimado de las reservas se calcula con la tarifa vigente: también cambiará en las ya creadas.",
                    "Volver", "Guardar", VentanaDialogo.IconoAceptar, false))
                return;
            Guardar();
        }

        private void btnCancelar_Click(object sender, RoutedEventArgs e)
        {
            if (VentanaDialogo.Preguntar("Descartar cambios", TipoDialogo.Aviso,
                    "¿Descartar los precios que has cambiado?", "Volverán los precios guardados.",
                    "Volver", "Descartar", VentanaDialogo.IconoAceptar, false))
                Descartar();
        }
    }
}
