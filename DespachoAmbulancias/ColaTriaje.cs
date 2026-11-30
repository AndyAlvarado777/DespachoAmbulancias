using System;
using System.Collections.Generic;
using DespachoAmbulancias.Models;

namespace DespachoAmbulancias.DataStructures
{
    public class ColaTriaje
    {
        private readonly List<Emergencia> _elementos = new();

        // Devuelve la cantidad de emergencias.
        public int Cantidad()
        {
            return _elementos.Count;
        }

        // Consulta la emergencia con mayor prioridad sin extraerla.
        public Emergencia Minimo()
        {
            if (_elementos.Count == 0)
                throw new InvalidOperationException("La cola de triaje está vacía.");

            return _elementos[0];
        }

        // Alias por compatibilidad si se invoca VerMinimo().
        public Emergencia VerMinimo()
        {
            return Minimo();
        }

        // Inserta una emergencia y reorganiza el heap hacia arriba.
        public void Insertar(Emergencia emergencia)
        {
            if (emergencia == null)
                throw new ArgumentNullException(nameof(emergencia));

            _elementos.Add(emergencia);

            int indice = _elementos.Count - 1;

            while (indice > 0)
            {
                int padre = (indice - 1) / 2;

                if (_elementos[indice].CompareTo(_elementos[padre]) >= 0)
                    break;

                Intercambiar(indice, padre);
                indice = padre;
            }
        }

        // Extrae la emergencia de mayor prioridad.
        public Emergencia ExtraerMinimo()
        {
            if (_elementos.Count == 0)
                throw new InvalidOperationException("La cola de triaje está vacía.");

            Emergencia minimo = _elementos[0];

            int ultimo = _elementos.Count - 1;
            _elementos[0] = _elementos[ultimo];
            _elementos.RemoveAt(ultimo);

            if (_elementos.Count > 0)
                Hundir(0);

            return minimo;
        }

        // Reorganiza el heap hacia abajo.
        private void Hundir(int indice)
        {
            int menor = indice;

            while (true)
            {
                int izquierdo = 2 * indice + 1;
                int derecho = 2 * indice + 2;

                if (izquierdo < _elementos.Count &&
                    _elementos[izquierdo].CompareTo(_elementos[menor]) < 0)
                {
                    menor = izquierdo;
                }

                if (derecho < _elementos.Count &&
                    _elementos[derecho].CompareTo(_elementos[menor]) < 0)
                {
                    menor = derecho;
                }

                if (menor == indice)
                    break;

                Intercambiar(indice, menor);
                indice = menor;
            }
        }

        // Intercambia dos elementos del heap.
        private void Intercambiar(int i, int j)
        {
            Emergencia temporal = _elementos[i];
            _elementos[i] = _elementos[j];
            _elementos[j] = temporal;
        }
    }
}
