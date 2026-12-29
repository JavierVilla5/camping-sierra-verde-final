using System;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace CampingSierraVerde
{
    public enum Tema { Claro, Oscuro }

    /// <summary>
    /// Preferencias de adaptación (RF-06): tema, tamaño de la interfaz y tooltips. No se guardan al cerrar.
    /// </summary>
    public static class Preferencias
    {
        public static readonly double[] Escalas = { 1.0, 1.15, 1.3 };

        public static Tema Tema { get; private set; }
        public static double Escala { get; private set; } = 1.0;

        public static bool Tooltips { get; set; } = true;

        /// <summary>Hace que cada ventana que se abra use el tamaño elegido.</summary>
        public static void Iniciar()
        {
            EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent,
                new RoutedEventHandler((s, e) => Escalar((Window)s)));
            // Si se desactivan los tooltips, se cancela su apertura en toda la aplicación
            EventManager.RegisterClassHandler(typeof(FrameworkElement), ToolTipService.ToolTipOpeningEvent,
                new ToolTipEventHandler((s, e) => { if (!Tooltips) e.Handled = true; }));
        }

        public static void Aplicar(Tema tema, double escala)
        {
            Tema = tema;
            Escala = escala;
            Application.Current.Resources.MergedDictionaries[0] =
                new ResourceDictionary { Source = new Uri("Temas/Tema" + tema + ".xaml", UriKind.Relative) };
            foreach (Window ventana in Application.Current.Windows) Escalar(ventana);
        }

        // Tamaño con el que se diseñó cada ventana, para poder volver a él
        private static readonly ConditionalWeakTable<Window, Medida> originales = new ConditionalWeakTable<Window, Medida>();

        private class Medida { public double Ancho, Alto, Escala = 1.0; }

        private static void Escalar(Window ventana)
        {
            var contenido = ventana.Content as FrameworkElement;
            if (contenido == null) return;

            var original = originales.GetValue(ventana, v => new Medida { Ancho = v.Width, Alto = v.Height });
            if (original.Escala == Escala) return;
            original.Escala = Escala;

            if (ventana.SizeToContent == SizeToContent.Manual)
            {
                // Ventanas de tamaño fijado: el contenido va dentro de una zona con barras de desplazamiento
                var zona = contenido as ZonaEscalada;
                if (zona == null)
                {
                    ventana.Content = null;
                    zona = new ZonaEscalada(ventana, contenido);
                    ventana.Content = zona;
                }
                zona.Ajustar();
            }
            else
            {
                // Diálogos que se ajustan a su contenido: crecen solos
                contenido.LayoutTransform = new ScaleTransform(Escala, Escala);
            }
            Redimensionar(ventana, original);
        }

        // La ventana crece lo mismo que su contenido, sin salirse del área de trabajo
        private static void Redimensionar(Window ventana, Medida original)
        {
            if (ventana.WindowState != WindowState.Normal) return;
            Rect pantalla = SystemParameters.WorkArea;
            double centroX = ventana.Left + ventana.ActualWidth / 2;
            double centroY = ventana.Top + ventana.ActualHeight / 2;

            if (!double.IsNaN(original.Ancho))
                ventana.Width = Math.Min(original.Ancho * Escala, pantalla.Width);
            if (ventana.SizeToContent == SizeToContent.Manual && !double.IsNaN(original.Alto))
                ventana.Height = Math.Min(original.Alto * Escala, pantalla.Height);
            ventana.UpdateLayout();

            ventana.Left = Math.Max(pantalla.Left, Math.Min(centroX - ventana.ActualWidth / 2, pantalla.Right - ventana.ActualWidth));
            ventana.Top = Math.Max(pantalla.Top, Math.Min(centroY - ventana.ActualHeight / 2, pantalla.Bottom - ventana.ActualHeight));
        }

        /// <summary>
        /// Escala el contenido de una ventana. Si no cabe, aparecen barras de desplazamiento.
        /// </summary>
        private class ZonaEscalada : ScrollViewer
        {
            private readonly Window ventana;
            private readonly FrameworkElement contenido;

            public ZonaEscalada(Window ventana, FrameworkElement contenido)
            {
                this.ventana = ventana;
                this.contenido = contenido;
                Focusable = false;
                Content = contenido;
                SizeChanged += (s, e) => Ajustar();
            }

            public void Ajustar()
            {
                contenido.LayoutTransform = new ScaleTransform(Escala, Escala);
                if (ActualWidth == 0) return;
                // Solo hay barra en la dirección en la que no cabe el tamaño mínimo de diseño. Se decide
                // aquí porque con «Auto» una barra ya visible se mantendría para siempre.
                double minimoAncho = (ventana.MinWidth - 16) * Escala;
                double minimoAlto = (ventana.MinHeight - 39) * Escala;
                bool faltaAncho = ActualWidth < minimoAncho - 1;
                bool faltaAlto = ActualHeight < minimoAlto - 1;
                HorizontalScrollBarVisibility = faltaAncho ? ScrollBarVisibility.Visible : ScrollBarVisibility.Hidden;
                VerticalScrollBarVisibility = faltaAlto ? ScrollBarVisibility.Visible : ScrollBarVisibility.Hidden;

                double ancho = ActualWidth - (faltaAlto ? SystemParameters.VerticalScrollBarWidth : 0);
                double alto = ActualHeight - (faltaAncho ? SystemParameters.HorizontalScrollBarHeight : 0);
                // El margen del contenido ocupa sitio aparte de su ancho y alto
                Thickness margen = contenido.Margin;
                contenido.Width = Math.Max(0, Math.Max(ancho, minimoAncho) / Escala - margen.Left - margen.Right);
                contenido.Height = Math.Max(0, Math.Max(alto, minimoAlto) / Escala - margen.Top - margen.Bottom);
            }
        }
    }
}
