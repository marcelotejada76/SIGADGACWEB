using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CapaModelo
{
    public class tbPolizaSeguro
    {

        public string CodigoPais_Matricula { get; set; }
        public string FECHA_REGISTRO { get; set; }
        public string FECHA_DESDE_RESPONSABILIDAD_CIVIL { get; set; }
        public string FECHA_HASTA_RESPONSABILIDAD_CIVL { get; set; }
        public string FECHA_DESDE_PERDIDA_LICENCIA { get; set; }
        public string FECHA_HASTA_PERDIDA_LICENCIA { get; set; }
        public string FECHA_DESDE_ACCIDENTE_PERSONAL { get; set; }
        public string FECHA_HASTA_ACCIDENTE_PERSONAL { get; set; }
        public string FECHA_DESDE_MUERTE_NATURAL { get; set; }
        public string FECHA_HASTA_MUERTE_NATURAL { get; set; }
        public string FECHA_DESDE_GASTOS_MEDICOS { get; set; }
        public string FECHA_HASTA_GASTOS_MEDICOS { get; set; }
        public string FECHA_DESDE_CAUCION { get; set; }
        public string FECHA_HASTA_CAUCION { get; set; }
        public Int32 NLIBRAS { get; set; }
        public Int32 PASAJEROS { get; set; }
        public Int32 TRIPULACION { get; set; }
        public Int32 NUMEROCERTIFICADO { get; set; }
        public string INCLUYE_INSTRUCCION { get; set; }
        public string USER_CR { get; set; }
        public string DATE_CR { get; set; }
        public string HORA_CR { get; set; }
        public string USER_MD { get; set; }
        public string DATE_MD { get; set; }
        public string HORA_MD { get; set; }
        public string PERMISO_OPERACION { get; set; }
        public string OBSERVACION { get; set; }
        public string ESTADO { get; set; }
        public string OBSERVACIONANULACION { get; set; }
        public string ESTADOEMPRESION { get; set; }
        public string CORREO { get; set; }
        public string NOMBRE_COMPANIA { get; set; }
        public bool DOCUMENTO_FIRMADO { get; set; }

        public List<tbPolizaSeguroPiloto> ListaPilotos { get; set; }

        public tbPolizaSeguro()
        {
            ListaPilotos = new List<tbPolizaSeguroPiloto>();
        }
    }
}
