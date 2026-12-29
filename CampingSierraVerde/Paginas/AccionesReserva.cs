using System.Collections.Generic;
using System.Windows;
using CampingSierraVerde.Modelo;
using CampingSierraVerde.Ventanas;

namespace CampingSierraVerde.Paginas
{
    /// <summary>
    /// Acciones sobre una reserva que se hacen igual desde el Inicio y desde Reservas
    /// (check-in, check-out y cancelar), para que se comporten y pregunten lo mismo en las dos pantallas
    /// (consistencia, RNF-01). Cada una pide confirmación y devuelve si se ha hecho.
    /// </summary>
    public static class AccionesReserva
    {
        public static bool PuedeHacerCheckIn(Reserva r, DatosCamping datos)
        {
            return r != null && (r.Estado == EstadoReserva.Confirmada || r.Estado == EstadoReserva.PendienteDePago)
                   && r.FechaEntrada.Date <= datos.Hoy.Date;
        }

        public static bool PuedeHacerCheckOut(Reserva r)
        {
            return r != null && r.Estado == EstadoReserva.EnCurso;
        }

        public static bool PuedeCancelar(Reserva r)
        {
            return r != null && (r.Estado == EstadoReserva.Confirmada || r.Estado == EstadoReserva.PendienteDePago);
        }

        /// <summary>Check-in (RF-20): avisa si el alojamiento no está listo o falta el pago.</summary>
        public static bool RegistrarLlegada(Reserva r, DatosCamping datos)
        {
            // No pueden coincidir dos estancias: antes hay que registrar la salida de la anterior
            Reserva dentro = datos.EstanciaEnCurso(r.Alojamiento, r);
            if (dentro != null)
            {
                VentanaDialogo.Error("No se puede registrar la llegada",
                    "Los clientes de la reserva " + dentro.Codigo + " (" + dentro.Titular + ") siguen en " +
                    r.AlojamientoNombre + ".",
                    "Registra antes su salida (check-out) en Reservas o cambia esta reserva de alojamiento.");
                return false;
            }

            var problemas = new List<string>();
            if (r.Alojamiento.Estado == EstadoAlojamiento.PendienteLimpieza)
                problemas.Add(r.AlojamientoNombre + " está pendiente de limpieza.");
            else if (r.Alojamiento.Estado == EstadoAlojamiento.EnReparacion)
                problemas.Add(r.AlojamientoNombre + " está en reparación.");
            if (r.Estado == EstadoReserva.PendienteDePago)
                problemas.Add("La reserva tiene el pago pendiente.");

            VentanaEstancia ventana = VentanaEstancia.Pedir(r, datos, false, problemas);
            if (ventana == null) return false;

            r.Estado = EstadoReserva.EnCurso;
            r.Alojamiento.Estado = EstadoAlojamiento.Ocupado;
            r.RegistroLlegada = ventana.Registro;
            return true;
        }

        /// <summary>Check-out (RF-20): la reserva termina; con desperfectos el alojamiento va a reparación.</summary>
        public static bool RegistrarSalida(Reserva r, DatosCamping datos)
        {
            var avisos = new List<string>();
            bool anticipada = r.FechaSalida.Date > datos.Hoy.Date;
            if (anticipada)
                avisos.Add("La salida estaba prevista para el " + r.FechaSalida.ToString("dd/MM/yyyy") +
                           ": se marchan antes de tiempo. Las noches que faltan quedarán libres.");

            VentanaEstancia ventana = VentanaEstancia.Pedir(r, datos, true, avisos);
            if (ventana == null) return false;

            r.Estado = EstadoReserva.Finalizada;
            r.Alojamiento.Estado = ventana.HayDesperfectos
                ? EstadoAlojamiento.EnReparacion : EstadoAlojamiento.PendienteLimpieza;
            r.RegistroSalida = ventana.Registro;
            if (ventana.HayDesperfectos)
            {
                // Queda en la ficha del alojamiento: así se ve qué hay que reparar en el aviso de Inicio
                string notas = (r.Alojamiento.Observaciones ?? "").Trim();
                r.Alojamiento.Observaciones = (notas.Length > 0 ? notas + "; " : "") + ventana.Desperfectos;
            }
            if (anticipada)
            {
                // Las noches que no se usan vuelven a estar libres; la fecha prevista queda anotada
                r.RegistroSalida += " Salida anticipada: estaba prevista para el " + r.FechaSalida.ToString("dd/MM/yyyy") + ".";
                r.FechaSalida = datos.Hoy.Date;
            }
            return true;
        }

        /// <summary>Cancelar (RF-16): confirmación del boceto 09, con «Volver» por defecto y el mismo verbo.</summary>
        public static bool Cancelar(Reserva r)
        {
            string mensaje = "¿Seguro que quieres cancelar la reserva " + r.Codigo + " de " + r.Titular + " (" +
                             r.FechaEntrada.ToString("dd/MM") + " – " + r.FechaSalida.ToString("dd/MM/yyyy") + ", " +
                             r.AlojamientoNombre + ")? Las fechas quedarán libres para otros clientes.";
            if (!VentanaDialogo.ConfirmarPeligro("Cancelar reserva", mensaje, "Cancelar reserva")) return false;

            r.Estado = EstadoReserva.Cancelada;
            return true;
        }
    }
}
