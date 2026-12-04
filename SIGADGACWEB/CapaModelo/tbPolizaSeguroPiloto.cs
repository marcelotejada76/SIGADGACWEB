using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CapaModelo
{
    public class tbPolizaSeguroPiloto
    {

        public string Matricula { get; set; }
        public string FECHA_REGISTRO { get; set; }
        public string NOMBRES_APELLIDOS { get; set; }
        public string LICENCIA { get; set; }
        public string HORAS_VUELO { get; set; }
        public string USER_CR { get; set; }
        public string DATE_CR { get; set; }
        public string HORA_CR { get; set; }
        public string USER_MD { get; set; }
        public string DATE_MD { get; set; }
        public string HORA_MD { get; set; }
        public Int16 EDAD { get; set; }
        public Int32 NUMEROCERTIFICADO { get; set; }
    }
}
