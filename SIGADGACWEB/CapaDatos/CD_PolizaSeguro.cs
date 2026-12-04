using CapaModelo;
using IBM.Data.DB2.iSeries;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Net.Mail;
using System.Net.Mime;
using System.Text;

namespace CapaDatos
{
    public class CD_PolizaSeguro
    {
        public static CD_PolizaSeguro _instancia = null;

        private CD_PolizaSeguro()
        {
        }

        public static CD_PolizaSeguro Instancia
        {
            get
            {
                if (_instancia == null)
                {
                    _instancia = new CD_PolizaSeguro();
                }
                return _instancia;
            }
        }

        public static bool EsEstadoAnulado(string estado)
        {
            string val = (estado ?? string.Empty).Trim().ToUpper();
            return val == "AN" || val == "ANULADO" || val == "ANULADA" || val == "N" || val == "I" || val == "INACTIVO" || val == "0";
        }

        public static bool EsEstadoImpreso(string estadoImpresion)
        {
            string val = (estadoImpresion ?? string.Empty).Trim().ToUpper();
            return val == "S" || val == "SI" || val == "Y" || val == "1" || val == "IMPRESO" || val == "IMPRESA" || val == "IM";
        }

        private static string SelectColumnasPoliza()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("SELECT ");
            sb.Append("OPPMAT AS ORIGEN_AERONAVE, ");
            sb.Append("OPPFE6 AS FECHA_REGISTRO, ");
            sb.Append("OPPNU1 AS NUMERO_CERTIFICADO, ");
            sb.Append("OPPFE7 AS FEC_DESDE_RESPONSABILIDAD_CIVL, ");
            sb.Append("OPPFE8 AS FEC_HASTA_RESPONSABILIDAD_CIVL, ");
            sb.Append("OPPFE9 AS FEC_DESDE_PERDIDA_LICENCIA, ");
            sb.Append("OPPF01 AS FEC_HASTA_PERDIDA_LICENCIA, ");
            sb.Append("OPPF02 AS FEC_DESDE_ACCIDENTESPERSONALES, ");
            sb.Append("OPPF03 AS FEC_HASTA_ACCIDENTESPERSONALES, ");
            sb.Append("OPPF04 AS FEC_DESDE_MUERTE_NATURAL, ");
            sb.Append("OPPF05 AS FEC_HASTA_MUERTE_NATURAL, ");
            sb.Append("OPPF06 AS FEC_DESDE_GASTOS_MEDICOS, ");
            sb.Append("OPPF07 AS FEC_HASTA_GASTOS_MEDICOS, ");
            sb.Append("OPPF08 AS FEC_DESDE_CAUCION, ");
            sb.Append("OPPF09 AS FEC_HASTA_CAUCION, ");
            sb.Append("OPPNLI AS NLIBRAS, ");
            sb.Append("OPPPAS AS PASAJEROS, ");
            sb.Append("OPPTRI AS TRIPULACION, ");
            sb.Append("OPPINC AS INCLUYE_INSTRUCCION, ");
            sb.Append("OPPUS9 AS USER_CR, ");
            sb.Append("OPPDA4 AS DATE_CR, ");
            sb.Append("OPPH02 AS HORA_CR, ");
            sb.Append("OPPU01 AS USER_MD, ");
            sb.Append("OPPDA5 AS DATE_MD, ");
            sb.Append("OPPH03 AS HORA_MD, ");
            sb.Append("OPPPER AS PERMISO_OPERACION, ");
            sb.Append("OPPOB2 AS OBSERVACION, ");
            sb.Append("OPPES3 AS ESTADO, ");
            sb.Append("OPPOB3 AS OBSERVACION_ANULACION, ");
            sb.Append("OPPES4 AS ESTADO_IMPRESION, ");
            sb.Append("OPPCOR AS CORREO ");
            sb.Append("FROM OPPAR5 ");
            return sb.ToString();
        }

        /// <summary>
        /// Obtiene el listado de pólizas de seguro registradas para una matrícula (OPPAR5).
        /// </summary>
        public List<tbPolizaSeguro> ListarPolizasPorMatricula(string matricula)
        {
            List<tbPolizaSeguro> lista = new List<tbPolizaSeguro>();
            string matriculaLimpia = (matricula ?? string.Empty).Trim().ToUpper();
            if (string.IsNullOrEmpty(matriculaLimpia))
                return lista;

            string query = SelectColumnasPoliza() + "WHERE OPPMAT = @Matricula ORDER BY OPPNU1 DESC, OPPFE6 DESC";

            try
            {
                using (iDB2Connection oConexion = new iDB2Connection(ConexionDB2.CadenaConexion))
                {
                    oConexion.Open();
                    using (iDB2Command cmd = new iDB2Command(query, oConexion))
                    {
                        cmd.DeriveParameters();
                        AsignarParametroTexto(cmd, "@Matricula", matriculaLimpia);

                        using (iDB2DataReader dr = cmd.ExecuteReader())
                        {
                            while (dr.Read())
                            {
                                lista.Add(MapearPoliza(dr));
                            }
                            dr.Close();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw ex;
            }

            return lista;
        }

        /// <summary>
        /// Obtiene una póliza de seguro específica junto con sus pilotos asociados.
        /// Prioriza la clave numérica OPPNU1 (NUMERO_CERTIFICADO) con respaldo por OPPFE6 para registros históricos.
        /// </summary>
        public tbPolizaSeguro ObtenerPoliza(string matricula, int numeroCertificado, string fechaRegistro = null)
        {
            tbPolizaSeguro poliza = null;
            string matriculaLimpia = (matricula ?? string.Empty).Trim().ToUpper();
            string fechaLimpia = NormalizarFechaYYYYMMDD(fechaRegistro);

            if (string.IsNullOrEmpty(matriculaLimpia))
                return null;
            if (numeroCertificado <= 0 && string.IsNullOrEmpty(fechaLimpia))
                return null;

            try
            {
                using (iDB2Connection oConexion = new iDB2Connection(ConexionDB2.CadenaConexion))
                {
                    oConexion.Open();
                    poliza = ObtenerPolizaInterno(oConexion, matriculaLimpia, numeroCertificado, fechaLimpia);

                    if (poliza != null)
                    {
                        poliza.ListaPilotos = ListarPilotosInterno(oConexion, matriculaLimpia, poliza.NUMEROCERTIFICADO, poliza.FECHA_REGISTRO);
                        poliza.NOMBRE_COMPANIA = ObtenerNombreCompaniaInterno(oConexion, matriculaLimpia);
                    }
                }
            }
            catch (Exception ex)
            {
                throw ex;
            }

            return poliza;
        }

        private tbPolizaSeguro ObtenerPolizaInterno(iDB2Connection oConexion, string matriculaLimpia, int numeroCertificado, string fechaLimpia)
        {
            tbPolizaSeguro poliza = null;
            string query;

            if (numeroCertificado > 0)
            {
                query = SelectColumnasPoliza() + "WHERE OPPMAT = @Matricula AND OPPNU1 = @NumeroCertificado";
            }
            else
            {
                query = SelectColumnasPoliza() + "WHERE OPPMAT = @Matricula AND OPPFE6 = @FechaRegistro";
            }

            using (iDB2Command cmd = new iDB2Command(query, oConexion))
            {
                cmd.DeriveParameters();
                AsignarParametroTexto(cmd, "@Matricula", matriculaLimpia);
                if (numeroCertificado > 0)
                    AsignarParametroEntero(cmd, "@NumeroCertificado", numeroCertificado);
                else
                    AsignarParametroFecha(cmd, "@FechaRegistro", fechaLimpia);

                using (iDB2DataReader dr = cmd.ExecuteReader())
                {
                    if (dr.Read())
                    {
                        poliza = MapearPoliza(dr);
                    }
                    dr.Close();
                }
            }

            return poliza;
        }

        /// <summary>
        /// Obtiene los pilotos registrados para una póliza específica (OPPAR6).
        /// </summary>
        public List<tbPolizaSeguroPiloto> ListarPilotosPorPoliza(string matricula, int numeroCertificado, string fechaRegistro = null)
        {
            string matriculaLimpia = (matricula ?? string.Empty).Trim().ToUpper();
            string fechaLimpia = NormalizarFechaYYYYMMDD(fechaRegistro);

            if (string.IsNullOrEmpty(matriculaLimpia))
                return new List<tbPolizaSeguroPiloto>();

            try
            {
                using (iDB2Connection oConexion = new iDB2Connection(ConexionDB2.CadenaConexion))
                {
                    oConexion.Open();
                    return ListarPilotosInterno(oConexion, matriculaLimpia, numeroCertificado, fechaLimpia);
                }
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }

        private List<tbPolizaSeguroPiloto> ListarPilotosInterno(iDB2Connection oConexion, string matricula, int numeroCertificado, string fechaRegistro)
        {
            List<tbPolizaSeguroPiloto> pilotos = new List<tbPolizaSeguroPiloto>();

            StringBuilder sbBase = new StringBuilder();
            sbBase.Append("SELECT ");
            sbBase.Append("OPPMA2 AS ORIGEN_AERONAVE, ");
            sbBase.Append("OPPF10 AS ORIGEN_OPPOLIZA_SEGURO, ");
            sbBase.Append("OPPNU2 AS NUMERO_CERTIFICADO, ");
            sbBase.Append("OPPNO1 AS NOMBRES_APELLIDOS, ");
            sbBase.Append("OPPEDA AS EDAD, ");
            sbBase.Append("OPPLIC AS LICENCIA, ");
            sbBase.Append("OPPH01 AS HORAS_VUELO, ");
            sbBase.Append("OPPU02 AS USER_CR, ");
            sbBase.Append("OPPDA6 AS DATE_CR, ");
            sbBase.Append("OPPH04 AS HORA_CR, ");
            sbBase.Append("OPPU03 AS USER_MD, ");
            sbBase.Append("OPPDA7 AS DATE_MD, ");
            sbBase.Append("OPPH05 AS HORA_MD ");
            sbBase.Append("FROM OPPAR6 ");

            if (numeroCertificado > 0)
            {
                string sqlByCert = sbBase.ToString() + "WHERE OPPMA2 = @Matricula AND OPPNU2 = @NumeroCertificado ORDER BY OPPNO1 ASC";
                using (iDB2Command cmd = new iDB2Command(sqlByCert, oConexion))
                {
                    cmd.DeriveParameters();
                    AsignarParametroTexto(cmd, "@Matricula", matricula);
                    AsignarParametroEntero(cmd, "@NumeroCertificado", numeroCertificado);
                    LeerPilotosDesdeCommand(cmd, pilotos);
                }
            }

            // Respaldo para registros históricos que aún no tenían OPPNU2 poblado
            if (pilotos.Count == 0 && !string.IsNullOrEmpty(fechaRegistro))
            {
                string sqlByFecha = sbBase.ToString() + "WHERE OPPMA2 = @Matricula AND OPPF10 = @FechaRegistro AND (OPPNU2 = 0 OR OPPNU2 IS NULL) ORDER BY OPPNO1 ASC";
                using (iDB2Command cmd = new iDB2Command(sqlByFecha, oConexion))
                {
                    cmd.DeriveParameters();
                    AsignarParametroTexto(cmd, "@Matricula", matricula);
                    AsignarParametroFecha(cmd, "@FechaRegistro", fechaRegistro);
                    LeerPilotosDesdeCommand(cmd, pilotos);
                }
            }

            return pilotos;
        }

        private static void LeerPilotosDesdeCommand(iDB2Command cmd, List<tbPolizaSeguroPiloto> pilotos)
        {
            using (iDB2DataReader dr = cmd.ExecuteReader())
            {
                while (dr.Read())
                {
                    tbPolizaSeguroPiloto piloto = new tbPolizaSeguroPiloto();
                    piloto.Matricula = LeerTexto(dr["ORIGEN_AERONAVE"]);
                    piloto.FECHA_REGISTRO = LeerFecha(dr["ORIGEN_OPPOLIZA_SEGURO"]);
                    piloto.NUMEROCERTIFICADO = LeerEntero(dr["NUMERO_CERTIFICADO"]);
                    piloto.NOMBRES_APELLIDOS = LeerTexto(dr["NOMBRES_APELLIDOS"]);
                    piloto.EDAD = LeerEnteroCorto(dr["EDAD"]);
                    piloto.LICENCIA = LeerTexto(dr["LICENCIA"]);
                    piloto.HORAS_VUELO = LeerTexto(dr["HORAS_VUELO"]);
                    piloto.USER_CR = LeerTexto(dr["USER_CR"]);
                    piloto.DATE_CR = LeerFecha(dr["DATE_CR"]);
                    piloto.HORA_CR = LeerTexto(dr["HORA_CR"]);
                    piloto.USER_MD = LeerTexto(dr["USER_MD"]);
                    piloto.DATE_MD = LeerFecha(dr["DATE_MD"]);
                    piloto.HORA_MD = LeerTexto(dr["HORA_MD"]);
                    pilotos.Add(piloto);
                }
                dr.Close();
            }
        }

        private int ObtenerSiguienteNumeroCertificado(iDB2Connection oConexion)
        {
            string sql = "SELECT IFNULL(MAX(OPPNU1), 0) + 1 FROM OPPAR5";
            using (iDB2Command cmd = new iDB2Command(sql, oConexion))
            {
                object result = cmd.ExecuteScalar();
                int siguiente = LeerEntero(result);
                return siguiente <= 0 ? 1 : siguiente;
            }
        }

        /// <summary>
        /// Inserta o actualiza la póliza de seguro (OPPAR5) y sincroniza sus pilotos (OPPAR6).
        /// Devuelve el número de certificado asignado o actualizado.
        /// </summary>
        public bool GuardarPoliza(tbPolizaSeguro poliza, string usuario, bool esEdicion, string fechaRegistroOriginal, out int numeroCertificadoResultante)
        {
            numeroCertificadoResultante = 0;

            if (poliza == null)
                throw new ArgumentNullException("poliza");

            string matricula = (poliza.CodigoPais_Matricula ?? string.Empty).Trim().ToUpper();
            string fechaRegistro = esEdicion && !string.IsNullOrWhiteSpace(fechaRegistroOriginal)
                ? NormalizarFechaYYYYMMDD(fechaRegistroOriginal)
                : NormalizarFechaYYYYMMDD(poliza.FECHA_REGISTRO);
            string usuarioAuditoria = (usuario ?? string.Empty).Trim().ToUpper();

            if (string.IsNullOrEmpty(matricula))
                throw new ArgumentException("La matrícula de la aeronave es obligatoria.");

            if (string.IsNullOrEmpty(fechaRegistro) || fechaRegistro.Length != 8)
                throw new ArgumentException("La fecha de registro es obligatoria.");

            string fechaSistema;
            string horaSistema;
            ObtenerFechaHoraSistema(out fechaSistema, out horaSistema);

            string incluyeInst = (poliza.INCLUYE_INSTRUCCION ?? "N").Trim().ToUpper();
            if (incluyeInst != "Y" && incluyeInst != "N")
                incluyeInst = "N";

            string permisoOperacion = (poliza.PERMISO_OPERACION ?? string.Empty).Trim().ToUpper();
            string observacion = (poliza.OBSERVACION ?? string.Empty).Trim().ToUpper();
            string correo = (poliza.CORREO ?? string.Empty).Trim();

            using (iDB2Connection oConexion = new iDB2Connection(ConexionDB2.CadenaConexion))
            {
                oConexion.Open();

                int numeroCertificado = poliza.NUMEROCERTIFICADO;

                if (esEdicion)
                {
                    tbPolizaSeguro existente = ObtenerPolizaInterno(oConexion, matricula, numeroCertificado, fechaRegistro);
                    if (existente == null)
                    {
                        throw new InvalidOperationException("No se encontró la póliza original para modificar. No se creó ningún registro nuevo.");
                    }

                    if (EsEstadoAnulado(existente.ESTADO))
                    {
                        throw new InvalidOperationException("No se puede modificar una póliza que se encuentra ANULADA.");
                    }

                    if (EsEstadoImpreso(existente.ESTADOEMPRESION))
                    {
                        throw new InvalidOperationException("No se puede modificar una póliza que ya fue IMPRESA.");
                    }

                    bool asignarCertificadoLegacy = existente.NUMEROCERTIFICADO <= 0;
                    int certParaGuardar = asignarCertificadoLegacy
                        ? ObtenerSiguienteNumeroCertificado(oConexion)
                        : existente.NUMEROCERTIFICADO;

                    StringBuilder sbUpdate = new StringBuilder();
                    sbUpdate.Append("UPDATE OPPAR5 SET ");
                    if (asignarCertificadoLegacy)
                    {
                        sbUpdate.Append("OPPNU1 = @OPPNU1_NEW, ");
                    }
                    sbUpdate.Append("OPPFE7 = @OPPFE7, OPPFE8 = @OPPFE8, ");
                    sbUpdate.Append("OPPFE9 = @OPPFE9, OPPF01 = @OPPF01, ");
                    sbUpdate.Append("OPPF02 = @OPPF02, OPPF03 = @OPPF03, ");
                    sbUpdate.Append("OPPF04 = @OPPF04, OPPF05 = @OPPF05, ");
                    sbUpdate.Append("OPPF06 = @OPPF06, OPPF07 = @OPPF07, ");
                    sbUpdate.Append("OPPF08 = @OPPF08, OPPF09 = @OPPF09, ");
                    sbUpdate.Append("OPPNLI = @OPPNLI, OPPPAS = @OPPPAS, ");
                    sbUpdate.Append("OPPTRI = @OPPTRI, OPPINC = @OPPINC, ");
                    sbUpdate.Append("OPPPER = @OPPPER, OPPOB2 = @OPPOB2, OPPCOR = @OPPCOR, ");
                    sbUpdate.Append("OPPU01 = @OPPU01, OPPDA5 = @OPPDA5, OPPH03 = @OPPH03 ");
                    if (asignarCertificadoLegacy)
                    {
                        sbUpdate.Append("WHERE OPPMAT = @OPPMAT AND OPPFE6 = @OPPFE6");
                    }
                    else
                    {
                        sbUpdate.Append("WHERE OPPMAT = @OPPMAT AND OPPNU1 = @OPPNU1");
                    }

                    using (iDB2Command cmd = new iDB2Command(sbUpdate.ToString(), oConexion))
                    {
                        cmd.DeriveParameters();
                        if (asignarCertificadoLegacy)
                        {
                            AsignarParametroEntero(cmd, "@OPPNU1_NEW", certParaGuardar);
                        }
                        AsignarParametroFecha(cmd, "@OPPFE7", poliza.FECHA_DESDE_RESPONSABILIDAD_CIVIL);
                        AsignarParametroFecha(cmd, "@OPPFE8", poliza.FECHA_HASTA_RESPONSABILIDAD_CIVL);
                        AsignarParametroFecha(cmd, "@OPPFE9", poliza.FECHA_DESDE_PERDIDA_LICENCIA);
                        AsignarParametroFecha(cmd, "@OPPF01", poliza.FECHA_HASTA_PERDIDA_LICENCIA);
                        AsignarParametroFecha(cmd, "@OPPF02", poliza.FECHA_DESDE_ACCIDENTE_PERSONAL);
                        AsignarParametroFecha(cmd, "@OPPF03", poliza.FECHA_HASTA_ACCIDENTE_PERSONAL);
                        AsignarParametroFecha(cmd, "@OPPF04", poliza.FECHA_DESDE_MUERTE_NATURAL);
                        AsignarParametroFecha(cmd, "@OPPF05", poliza.FECHA_HASTA_MUERTE_NATURAL);
                        AsignarParametroFecha(cmd, "@OPPF06", poliza.FECHA_DESDE_GASTOS_MEDICOS);
                        AsignarParametroFecha(cmd, "@OPPF07", poliza.FECHA_HASTA_GASTOS_MEDICOS);
                        AsignarParametroFecha(cmd, "@OPPF08", poliza.FECHA_DESDE_CAUCION);
                        AsignarParametroFecha(cmd, "@OPPF09", poliza.FECHA_HASTA_CAUCION);
                        AsignarParametroEntero(cmd, "@OPPNLI", poliza.NLIBRAS);
                        AsignarParametroEntero(cmd, "@OPPPAS", poliza.PASAJEROS);
                        AsignarParametroEntero(cmd, "@OPPTRI", poliza.TRIPULACION);
                        AsignarParametroTexto(cmd, "@OPPINC", incluyeInst);
                        AsignarParametroTexto(cmd, "@OPPPER", permisoOperacion);
                        AsignarParametroTexto(cmd, "@OPPOB2", observacion);
                        AsignarParametroTexto(cmd, "@OPPCOR", correo);
                        AsignarParametroTexto(cmd, "@OPPU01", usuarioAuditoria);
                        AsignarParametroFecha(cmd, "@OPPDA5", fechaSistema);
                        AsignarParametroHora(cmd, "@OPPH03", horaSistema);
                        AsignarParametroTexto(cmd, "@OPPMAT", matricula);
                        if (asignarCertificadoLegacy)
                        {
                            AsignarParametroFecha(cmd, "@OPPFE6", fechaRegistro);
                        }
                        else
                        {
                            AsignarParametroEntero(cmd, "@OPPNU1", certParaGuardar);
                        }

                        int filasActualizadas = cmd.ExecuteNonQuery();
                        if (filasActualizadas <= 0)
                        {
                            throw new InvalidOperationException("No se pudo actualizar el registro en OPPAR5.");
                        }
                    }

                    numeroCertificado = certParaGuardar;
                    fechaRegistro = existente.FECHA_REGISTRO;
                }
                else
                {
                    numeroCertificado = ObtenerSiguienteNumeroCertificado(oConexion);

                    StringBuilder sbInsert = new StringBuilder();
                    sbInsert.Append("INSERT INTO OPPAR5 (");
                    sbInsert.Append("OPPMAT, OPPFE6, OPPNU1, OPPFE7, OPPFE8, OPPFE9, OPPF01, ");
                    sbInsert.Append("OPPF02, OPPF03, OPPF04, OPPF05, OPPF06, OPPF07, ");
                    sbInsert.Append("OPPF08, OPPF09, OPPNLI, OPPPAS, OPPTRI, OPPINC, ");
                    sbInsert.Append("OPPUS9, OPPDA4, OPPH02, OPPU01, OPPDA5, OPPH03, ");
                    sbInsert.Append("OPPPER, OPPOB2, OPPES3, OPPOB3, OPPES4, OPPCOR");
                    sbInsert.Append(") VALUES (");
                    sbInsert.Append("@OPPMAT, @OPPFE6, @OPPNU1, @OPPFE7, @OPPFE8, @OPPFE9, @OPPF01, ");
                    sbInsert.Append("@OPPF02, @OPPF03, @OPPF04, @OPPF05, @OPPF06, @OPPF07, ");
                    sbInsert.Append("@OPPF08, @OPPF09, @OPPNLI, @OPPPAS, @OPPTRI, @OPPINC, ");
                    sbInsert.Append("@OPPUS9, @OPPDA4, @OPPH02, @OPPU01, @OPPDA5, @OPPH03, ");
                    sbInsert.Append("@OPPPER, @OPPOB2, @OPPES3, @OPPOB3, @OPPES4, @OPPCOR)");

                    using (iDB2Command cmd = new iDB2Command(sbInsert.ToString(), oConexion))
                    {
                        cmd.DeriveParameters();
                        AsignarParametroTexto(cmd, "@OPPMAT", matricula);
                        AsignarParametroFecha(cmd, "@OPPFE6", fechaRegistro);
                        AsignarParametroEntero(cmd, "@OPPNU1", numeroCertificado);
                        AsignarParametroFecha(cmd, "@OPPFE7", poliza.FECHA_DESDE_RESPONSABILIDAD_CIVIL);
                        AsignarParametroFecha(cmd, "@OPPFE8", poliza.FECHA_HASTA_RESPONSABILIDAD_CIVL);
                        AsignarParametroFecha(cmd, "@OPPFE9", poliza.FECHA_DESDE_PERDIDA_LICENCIA);
                        AsignarParametroFecha(cmd, "@OPPF01", poliza.FECHA_HASTA_PERDIDA_LICENCIA);
                        AsignarParametroFecha(cmd, "@OPPF02", poliza.FECHA_DESDE_ACCIDENTE_PERSONAL);
                        AsignarParametroFecha(cmd, "@OPPF03", poliza.FECHA_HASTA_ACCIDENTE_PERSONAL);
                        AsignarParametroFecha(cmd, "@OPPF04", poliza.FECHA_DESDE_MUERTE_NATURAL);
                        AsignarParametroFecha(cmd, "@OPPF05", poliza.FECHA_HASTA_MUERTE_NATURAL);
                        AsignarParametroFecha(cmd, "@OPPF06", poliza.FECHA_DESDE_GASTOS_MEDICOS);
                        AsignarParametroFecha(cmd, "@OPPF07", poliza.FECHA_HASTA_GASTOS_MEDICOS);
                        AsignarParametroFecha(cmd, "@OPPF08", poliza.FECHA_DESDE_CAUCION);
                        AsignarParametroFecha(cmd, "@OPPF09", poliza.FECHA_HASTA_CAUCION);
                        AsignarParametroEntero(cmd, "@OPPNLI", poliza.NLIBRAS);
                        AsignarParametroEntero(cmd, "@OPPPAS", poliza.PASAJEROS);
                        AsignarParametroEntero(cmd, "@OPPTRI", poliza.TRIPULACION);
                        AsignarParametroTexto(cmd, "@OPPINC", incluyeInst);
                        AsignarParametroTexto(cmd, "@OPPUS9", usuarioAuditoria);
                        AsignarParametroFecha(cmd, "@OPPDA4", fechaSistema);
                        AsignarParametroHora(cmd, "@OPPH02", horaSistema);
                        AsignarParametroTexto(cmd, "@OPPU01", string.Empty);
                        AsignarParametroFecha(cmd, "@OPPDA5", string.Empty);
                        AsignarParametroHora(cmd, "@OPPH03", string.Empty);
                        AsignarParametroTexto(cmd, "@OPPPER", permisoOperacion);
                        AsignarParametroTexto(cmd, "@OPPOB2", observacion);
                        AsignarParametroEstadoPoliza(cmd, "@OPPES3", false);
                        AsignarParametroTexto(cmd, "@OPPOB3", string.Empty);
                        AsignarParametroEstadoImpresion(cmd, "@OPPES4", false);
                        AsignarParametroTexto(cmd, "@OPPCOR", correo);

                        cmd.ExecuteNonQuery();
                    }
                }

                // Sincronizar detalle de pilotos (OPPAR6)
                EliminarPilotosInterno(oConexion, matricula, numeroCertificado, fechaRegistro);

                if (poliza.ListaPilotos != null && poliza.ListaPilotos.Count > 0)
                {
                    StringBuilder sbInsertPiloto = new StringBuilder();
                    sbInsertPiloto.Append("INSERT INTO OPPAR6 (");
                    sbInsertPiloto.Append("OPPMA2, OPPF10, OPPNU2, OPPNO1, OPPEDA, OPPLIC, OPPH01, ");
                    sbInsertPiloto.Append("OPPU02, OPPDA6, OPPH04, OPPU03, OPPDA7, OPPH05");
                    sbInsertPiloto.Append(") VALUES (");
                    sbInsertPiloto.Append("@OPPMA2, @OPPF10, @OPPNU2, @OPPNO1, @OPPEDA, @OPPLIC, @OPPH01, ");
                    sbInsertPiloto.Append("@OPPU02, @OPPDA6, @OPPH04, @OPPU03, @OPPDA7, @OPPH05)");

                    using (iDB2Command cmdPiloto = new iDB2Command(sbInsertPiloto.ToString(), oConexion))
                    {
                        cmdPiloto.DeriveParameters();

                        foreach (tbPolizaSeguroPiloto piloto in poliza.ListaPilotos)
                        {
                            if (piloto == null)
                                continue;

                            string nombres = (piloto.NOMBRES_APELLIDOS ?? string.Empty).Trim().ToUpper();
                            string licencia = (piloto.LICENCIA ?? string.Empty).Trim().ToUpper();
                            string horas = (piloto.HORAS_VUELO ?? string.Empty).Trim();

                            if (string.IsNullOrEmpty(nombres) && string.IsNullOrEmpty(licencia))
                                continue;

                            bool tieneCreacionPrevia = !string.IsNullOrWhiteSpace(piloto.USER_CR);
                            string userCr = tieneCreacionPrevia ? piloto.USER_CR.Trim().ToUpper() : usuarioAuditoria;
                            string dateCr = tieneCreacionPrevia ? NormalizarFechaYYYYMMDD(piloto.DATE_CR) : fechaSistema;
                            string horaCr = tieneCreacionPrevia ? (piloto.HORA_CR ?? string.Empty).Trim() : horaSistema;
                            string userMd = tieneCreacionPrevia ? usuarioAuditoria : string.Empty;
                            string dateMd = tieneCreacionPrevia ? fechaSistema : string.Empty;
                            string horaMd = tieneCreacionPrevia ? horaSistema : string.Empty;

                            AsignarParametroTexto(cmdPiloto, "@OPPMA2", matricula);
                            AsignarParametroFecha(cmdPiloto, "@OPPF10", fechaRegistro);
                            AsignarParametroEntero(cmdPiloto, "@OPPNU2", numeroCertificado);
                            AsignarParametroTexto(cmdPiloto, "@OPPNO1", nombres);
                            AsignarParametroEntero(cmdPiloto, "@OPPEDA", piloto.EDAD);
                            AsignarParametroTexto(cmdPiloto, "@OPPLIC", licencia);
                            AsignarParametroNumeroOTexto(cmdPiloto, "@OPPH01", horas);
                            AsignarParametroTexto(cmdPiloto, "@OPPU02", userCr);
                            AsignarParametroFecha(cmdPiloto, "@OPPDA6", dateCr);
                            AsignarParametroHora(cmdPiloto, "@OPPH04", horaCr);
                            AsignarParametroTexto(cmdPiloto, "@OPPU03", userMd);
                            AsignarParametroFecha(cmdPiloto, "@OPPDA7", dateMd);
                            AsignarParametroHora(cmdPiloto, "@OPPH05", horaMd);

                            cmdPiloto.ExecuteNonQuery();
                        }
                    }
                }

                numeroCertificadoResultante = numeroCertificado;
            }

            return true;
        }

        /// <summary>
        /// Marca una póliza como IMPRESA (OPPES4) y actualiza auditoría de modificación.
        /// Una vez impresa, no podrá ser editada.
        /// </summary>
        public bool MarcarPolizaImpresa(string matricula, int numeroCertificado, string fechaRegistro, string usuario)
        {
            string matriculaLimpia = (matricula ?? string.Empty).Trim().ToUpper();
            string fechaLimpia = NormalizarFechaYYYYMMDD(fechaRegistro);
            string usuarioAuditoria = (usuario ?? string.Empty).Trim().ToUpper();

            if (string.IsNullOrEmpty(matriculaLimpia))
                return false;

            string fechaSistema;
            string horaSistema;
            ObtenerFechaHoraSistema(out fechaSistema, out horaSistema);

            using (iDB2Connection oConexion = new iDB2Connection(ConexionDB2.CadenaConexion))
            {
                oConexion.Open();

                string sql = numeroCertificado > 0
                    ? "UPDATE OPPAR5 SET OPPES4 = @OPPES4, OPPU01 = @OPPU01, OPPDA5 = @OPPDA5, OPPH03 = @OPPH03 WHERE OPPMAT = @OPPMAT AND OPPNU1 = @OPPNU1"
                    : "UPDATE OPPAR5 SET OPPES4 = @OPPES4, OPPU01 = @OPPU01, OPPDA5 = @OPPDA5, OPPH03 = @OPPH03 WHERE OPPMAT = @OPPMAT AND OPPFE6 = @OPPFE6";

                using (iDB2Command cmd = new iDB2Command(sql, oConexion))
                {
                    cmd.DeriveParameters();
                    AsignarParametroEstadoImpresion(cmd, "@OPPES4", true);
                    AsignarParametroTexto(cmd, "@OPPU01", usuarioAuditoria);
                    AsignarParametroFecha(cmd, "@OPPDA5", fechaSistema);
                    AsignarParametroHora(cmd, "@OPPH03", horaSistema);
                    AsignarParametroTexto(cmd, "@OPPMAT", matriculaLimpia);
                    if (numeroCertificado > 0)
                        AsignarParametroEntero(cmd, "@OPPNU1", numeroCertificado);
                    else
                        AsignarParametroFecha(cmd, "@OPPFE6", fechaLimpia);

                    return cmd.ExecuteNonQuery() > 0;
                }
            }
        }

        /// <summary>
        /// Anula una póliza de seguro registrando el estado (OPPES3) y la observación de anulación (OPPOB3).
        /// Reemplaza la eliminación física del registro.
        /// </summary>
        public bool AnularPoliza(string matricula, int numeroCertificado, string fechaRegistro, string observacionAnulacion, string usuario)
        {
            string matriculaLimpia = (matricula ?? string.Empty).Trim().ToUpper();
            string fechaLimpia = NormalizarFechaYYYYMMDD(fechaRegistro);
            string obsLimpia = (observacionAnulacion ?? string.Empty).Trim().ToUpper();
            string usuarioAuditoria = (usuario ?? string.Empty).Trim().ToUpper();

            if (string.IsNullOrEmpty(matriculaLimpia))
                throw new ArgumentException("La matrícula de la aeronave es obligatoria.");

            if (string.IsNullOrEmpty(obsLimpia))
                throw new ArgumentException("Debe ingresar el motivo u observación de anulación.");

            string fechaSistema;
            string horaSistema;
            ObtenerFechaHoraSistema(out fechaSistema, out horaSistema);

            using (iDB2Connection oConexion = new iDB2Connection(ConexionDB2.CadenaConexion))
            {
                oConexion.Open();

                tbPolizaSeguro existente = ObtenerPolizaInterno(oConexion, matriculaLimpia, numeroCertificado, fechaLimpia);
                if (existente == null)
                    throw new InvalidOperationException("No se encontró la póliza seleccionada para anular.");

                if (EsEstadoAnulado(existente.ESTADO))
                    throw new InvalidOperationException("La póliza seleccionada ya se encuentra anulada.");

                bool usarCertificado = existente.NUMEROCERTIFICADO > 0;
                string sql = usarCertificado
                    ? "UPDATE OPPAR5 SET OPPES3 = @OPPES3, OPPOB3 = @OPPOB3, OPPU01 = @OPPU01, OPPDA5 = @OPPDA5, OPPH03 = @OPPH03 WHERE OPPMAT = @OPPMAT AND OPPNU1 = @OPPNU1"
                    : "UPDATE OPPAR5 SET OPPES3 = @OPPES3, OPPOB3 = @OPPOB3, OPPU01 = @OPPU01, OPPDA5 = @OPPDA5, OPPH03 = @OPPH03 WHERE OPPMAT = @OPPMAT AND OPPFE6 = @OPPFE6";

                using (iDB2Command cmd = new iDB2Command(sql, oConexion))
                {
                    cmd.DeriveParameters();
                    AsignarParametroEstadoPoliza(cmd, "@OPPES3", true);
                    AsignarParametroTexto(cmd, "@OPPOB3", obsLimpia);
                    AsignarParametroTexto(cmd, "@OPPU01", usuarioAuditoria);
                    AsignarParametroFecha(cmd, "@OPPDA5", fechaSistema);
                    AsignarParametroHora(cmd, "@OPPH03", horaSistema);
                    AsignarParametroTexto(cmd, "@OPPMAT", matriculaLimpia);
                    if (usarCertificado)
                        AsignarParametroEntero(cmd, "@OPPNU1", existente.NUMEROCERTIFICADO);
                    else
                        AsignarParametroFecha(cmd, "@OPPFE6", existente.FECHA_REGISTRO);

                    return cmd.ExecuteNonQuery() > 0;
                }
            }
        }

        /// <summary>
        /// Obtiene el nombre de la compañía asociada a una matrícula consultando AERAR1 y CIAARC.
        /// </summary>
        public string ObtenerNombreCompaniaPorMatricula(string matricula)
        {
            string matriculaLimpia = (matricula ?? string.Empty).Trim().ToUpper();
            if (string.IsNullOrEmpty(matriculaLimpia))
                return string.Empty;

            try
            {
                using (iDB2Connection oConexion = new iDB2Connection(ConexionDB2.CadenaConexion))
                {
                    oConexion.Open();
                    return ObtenerNombreCompaniaInterno(oConexion, matriculaLimpia);
                }
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        private string ObtenerNombreCompaniaInterno(iDB2Connection oConexion, string matriculaLimpia)
        {
            string sqlPrincipal =
                "SELECT " +
                "  COALESCE(NULLIF(RTRIM(LTRIM(C1.CIANOM)), ''), NULLIF(RTRIM(LTRIM(C2.CIANOM)), ''), NULLIF(RTRIM(LTRIM(C3.CIANOM)), ''), RTRIM(LTRIM(A.AERCO1)), '') AS NOMBRE_COMPANIA " +
                "FROM AERAR1 A " +
                "LEFT JOIN CIAARC C1 ON C1.CIAOI2 = A.AEROI1 AND A.AEROI1 > 0 " +
                "LEFT JOIN CIAARC C2 ON C2.CIAOID = A.AEROID AND A.AEROID > 0 " +
                "LEFT JOIN CIAARC C3 ON C3.CIACOD = A.AERCO1 AND RTRIM(LTRIM(A.AERCO1)) <> '' " +
                "WHERE A.AERMAT = @Matricula " +
                "FETCH FIRST 1 ROW ONLY";

            try
            {
                using (iDB2Command cmd = new iDB2Command(sqlPrincipal, oConexion))
                {
                    cmd.DeriveParameters();
                    AsignarParametroTexto(cmd, "@Matricula", matriculaLimpia);
                    object res = cmd.ExecuteScalar();
                    string nombre = LeerTexto(res);
                    if (!string.IsNullOrEmpty(nombre))
                        return nombre;
                }
            }
            catch (Exception)
            {
                // Respaldo por código OACI (AERCO1 -> CIAARC.CIACOD)
                try
                {
                    string sqlFallback =
                        "SELECT COALESCE(NULLIF(RTRIM(LTRIM(C.CIANOM)), ''), RTRIM(LTRIM(A.AERCO1)), '') AS NOMBRE_COMPANIA " +
                        "FROM AERAR1 A " +
                        "LEFT JOIN CIAARC C ON C.CIACOD = A.AERCO1 " +
                        "WHERE A.AERMAT = @Matricula " +
                        "FETCH FIRST 1 ROW ONLY";

                    using (iDB2Command cmd = new iDB2Command(sqlFallback, oConexion))
                    {
                        cmd.DeriveParameters();
                        AsignarParametroTexto(cmd, "@Matricula", matriculaLimpia);
                        object res = cmd.ExecuteScalar();
                        return LeerTexto(res);
                    }
                }
                catch (Exception)
                {
                    return string.Empty;
                }
            }

            return string.Empty;
        }

        /// <summary>
        /// Envía por correo electrónico el certificado PDF de la póliza de seguro usando el servidor SMTP institucional.
        /// </summary>
        public bool EnviarCorreoPoliza(tbPolizaSeguro poliza, string correoDestino, byte[] pdfBytes, string nombreArchivo)
        {
            if (poliza == null || string.IsNullOrWhiteSpace(correoDestino))
                return false;

            string servidorSmtp = ConexionDB2.DireccionCorreo();
            if (string.IsNullOrWhiteSpace(servidorSmtp))
                return false;

            string noreply = "no_reply@aviacioncivil.gob.ec";
            string matricula = (poliza.CodigoPais_Matricula ?? string.Empty).Trim().ToUpper();
            string numCert = poliza.NUMEROCERTIFICADO > 0 ? poliza.NUMEROCERTIFICADO.ToString() : "-";
            string fechaReg = FormatearFechaCorreo(poliza.FECHA_REGISTRO);
            string rcDesde = FormatearFechaCorreo(poliza.FECHA_DESDE_RESPONSABILIDAD_CIVIL);
            string rcHasta = FormatearFechaCorreo(poliza.FECHA_HASTA_RESPONSABILIDAD_CIVL);

            string asunto = "Certificado de Póliza de Seguro N° " + numCert + " - Aeronave " + matricula;

            StringBuilder body = new StringBuilder();
            body.Append("<div style='font-family:Arial,sans-serif;font-size:13px;color:#2c3e50;'>");
            body.Append("<p>Estimado/a,</p>");
            body.Append("<p>Se adjunta el Certificado de Registro de Póliza de Seguro generado en el Sistema Integrado de Gestión (SIGADGACWEB).</p>");
            body.Append("<table border='1' cellpadding='6' cellspacing='0' style='border-collapse:collapse;border-color:#ced4da;font-size:13px;width:100%;max-width:650px;'>");
            body.Append("<tr style='background-color:#0f4c81;color:#ffffff;'><th colspan='2' style='text-align:left;'>Detalle de la Póliza</th></tr>");
            body.Append("<tr><td style='background-color:#f4f7fa;font-weight:bold;width:40%;'>N° Certificado</td><td>" + numCert + "</td></tr>");
            body.Append("<tr><td style='background-color:#f4f7fa;font-weight:bold;'>Matrícula Aeronave</td><td>" + matricula + "</td></tr>");
            body.Append("<tr><td style='background-color:#f4f7fa;font-weight:bold;'>Compañía</td><td>" + (string.IsNullOrWhiteSpace(poliza.NOMBRE_COMPANIA) ? "-" : poliza.NOMBRE_COMPANIA) + "</td></tr>");
            body.Append("<tr><td style='background-color:#f4f7fa;font-weight:bold;'>Fecha Registro</td><td>" + fechaReg + "</td></tr>");
            body.Append("<tr><td style='background-color:#f4f7fa;font-weight:bold;'>Permiso de Operación</td><td>" + (string.IsNullOrWhiteSpace(poliza.PERMISO_OPERACION) ? "-" : poliza.PERMISO_OPERACION) + "</td></tr>");
            body.Append("<tr><td style='background-color:#f4f7fa;font-weight:bold;'>Responsabilidad Civil</td><td>Desde: " + rcDesde + " &nbsp;|&nbsp; Hasta: " + rcHasta + "</td></tr>");
            body.Append("<tr><td style='background-color:#f4f7fa;font-weight:bold;'>Observación</td><td>" + (string.IsNullOrWhiteSpace(poliza.OBSERVACION) ? "-" : poliza.OBSERVACION) + "</td></tr>");
            body.Append("</table>");
            body.Append("<p style='margin-top:16px;color:#6c757d;font-size:12px;'>Por favor no responda a este correo.<br/>Saludos cordiales,<br/><strong>Dirección General de Aviación Civil</strong></p>");
            body.Append("</div>");

            try
            {
                using (MailMessage correo = new MailMessage())
                {
                    correo.From = new MailAddress(noreply);

                    string[] destinatarios = correoDestino.Split(new char[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries);
                    foreach (string dest in destinatarios)
                    {
                        string limpio = dest.Trim();
                        if (!string.IsNullOrEmpty(limpio))
                        {
                            correo.To.Add(limpio);
                        }
                    }

                    if (correo.To.Count == 0)
                        return false;

                    correo.Subject = asunto;
                    correo.Body = body.ToString();
                    correo.IsBodyHtml = true;
                    correo.Priority = MailPriority.Normal;

                    if (pdfBytes != null && pdfBytes.Length > 0)
                    {
                        MemoryStream msAdjunto = new MemoryStream(pdfBytes);
                        Attachment adjunto = new Attachment(msAdjunto, nombreArchivo, MediaTypeNames.Application.Pdf);
                        correo.Attachments.Add(adjunto);
                    }

                    using (SmtpClient smtp = new SmtpClient(servidorSmtp.Trim()))
                    {
                        smtp.Send(correo);
                    }
                }
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static string FormatearFechaCorreo(string yyyymmdd)
        {
            if (string.IsNullOrWhiteSpace(yyyymmdd))
                return "-";
            string limpia = yyyymmdd.Trim();
            if (limpia.Length == 8 && limpia != "00000000")
                return limpia.Substring(0, 4) + "-" + limpia.Substring(4, 2) + "-" + limpia.Substring(6, 2);
            return limpia;
        }

        private void EliminarPilotosInterno(iDB2Connection oConexion, string matricula, int numeroCertificado, string fechaRegistro)
        {
            if (numeroCertificado > 0)
            {
                string sqlCert = "DELETE FROM OPPAR6 WHERE OPPMA2 = @Matricula AND OPPNU2 = @NumeroCertificado";
                using (iDB2Command cmd = new iDB2Command(sqlCert, oConexion))
                {
                    cmd.DeriveParameters();
                    AsignarParametroTexto(cmd, "@Matricula", matricula);
                    AsignarParametroEntero(cmd, "@NumeroCertificado", numeroCertificado);
                    cmd.ExecuteNonQuery();
                }
            }

            if (!string.IsNullOrEmpty(fechaRegistro))
            {
                string sqlLegacy = "DELETE FROM OPPAR6 WHERE OPPMA2 = @Matricula AND OPPF10 = @FechaRegistro AND (OPPNU2 = 0 OR OPPNU2 IS NULL)";
                using (iDB2Command cmd = new iDB2Command(sqlLegacy, oConexion))
                {
                    cmd.DeriveParameters();
                    AsignarParametroTexto(cmd, "@Matricula", matricula);
                    AsignarParametroFecha(cmd, "@FechaRegistro", fechaRegistro);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        private static void ObtenerFechaHoraSistema(out string fechaSistema, out string horaSistema)
        {
            var oSistema = CD_Sistema.Instancia.GetFechaHoraSistema();
            fechaSistema = (oSistema != null && !string.IsNullOrWhiteSpace(oSistema.FechaSistema))
                ? oSistema.FechaSistema.Trim()
                : DateTime.Now.ToString("yyyyMMdd");
            horaSistema = (oSistema != null && !string.IsNullOrWhiteSpace(oSistema.HoraSistema))
                ? oSistema.HoraSistema.Trim()
                : DateTime.Now.ToString("HH:mm:ss");
        }

        private tbPolizaSeguro MapearPoliza(iDB2DataReader dr)
        {
            tbPolizaSeguro p = new tbPolizaSeguro();
            p.CodigoPais_Matricula = LeerTexto(dr["ORIGEN_AERONAVE"]);
            p.FECHA_REGISTRO = LeerFecha(dr["FECHA_REGISTRO"]);
            p.NUMEROCERTIFICADO = LeerEntero(dr["NUMERO_CERTIFICADO"]);
            p.FECHA_DESDE_RESPONSABILIDAD_CIVIL = LeerFecha(dr["FEC_DESDE_RESPONSABILIDAD_CIVL"]);
            p.FECHA_HASTA_RESPONSABILIDAD_CIVL = LeerFecha(dr["FEC_HASTA_RESPONSABILIDAD_CIVL"]);
            p.FECHA_DESDE_PERDIDA_LICENCIA = LeerFecha(dr["FEC_DESDE_PERDIDA_LICENCIA"]);
            p.FECHA_HASTA_PERDIDA_LICENCIA = LeerFecha(dr["FEC_HASTA_PERDIDA_LICENCIA"]);
            p.FECHA_DESDE_ACCIDENTE_PERSONAL = LeerFecha(dr["FEC_DESDE_ACCIDENTESPERSONALES"]);
            p.FECHA_HASTA_ACCIDENTE_PERSONAL = LeerFecha(dr["FEC_HASTA_ACCIDENTESPERSONALES"]);
            p.FECHA_DESDE_MUERTE_NATURAL = LeerFecha(dr["FEC_DESDE_MUERTE_NATURAL"]);
            p.FECHA_HASTA_MUERTE_NATURAL = LeerFecha(dr["FEC_HASTA_MUERTE_NATURAL"]);
            p.FECHA_DESDE_GASTOS_MEDICOS = LeerFecha(dr["FEC_DESDE_GASTOS_MEDICOS"]);
            p.FECHA_HASTA_GASTOS_MEDICOS = LeerFecha(dr["FEC_HASTA_GASTOS_MEDICOS"]);
            p.FECHA_DESDE_CAUCION = LeerFecha(dr["FEC_DESDE_CAUCION"]);
            p.FECHA_HASTA_CAUCION = LeerFecha(dr["FEC_HASTA_CAUCION"]);
            p.NLIBRAS = LeerEntero(dr["NLIBRAS"]);
            p.PASAJEROS = LeerEntero(dr["PASAJEROS"]);
            p.TRIPULACION = LeerEntero(dr["TRIPULACION"]);
            p.INCLUYE_INSTRUCCION = LeerTexto(dr["INCLUYE_INSTRUCCION"]);
            p.USER_CR = LeerTexto(dr["USER_CR"]);
            p.DATE_CR = LeerFecha(dr["DATE_CR"]);
            p.HORA_CR = LeerTexto(dr["HORA_CR"]);
            p.USER_MD = LeerTexto(dr["USER_MD"]);
            p.DATE_MD = LeerFecha(dr["DATE_MD"]);
            p.HORA_MD = LeerTexto(dr["HORA_MD"]);
            p.PERMISO_OPERACION = LeerTexto(dr["PERMISO_OPERACION"]);
            p.OBSERVACION = LeerTexto(dr["OBSERVACION"]);
            p.ESTADO = LeerTexto(dr["ESTADO"]);
            p.OBSERVACIONANULACION = LeerTexto(dr["OBSERVACION_ANULACION"]);
            p.ESTADOEMPRESION = LeerTexto(dr["ESTADO_IMPRESION"]);
            p.CORREO = LeerTexto(dr["CORREO"]);
            return p;
        }

        private static string LeerTexto(object valor)
        {
            if (valor == null || valor == DBNull.Value)
                return string.Empty;
            return valor.ToString().Trim();
        }

        private static string LeerFecha(object valor)
        {
            if (valor == null || valor == DBNull.Value)
                return string.Empty;

            if (valor is DateTime)
            {
                DateTime dt = (DateTime)valor;
                return dt.Year <= 1 ? string.Empty : dt.ToString("yyyyMMdd");
            }

            string texto = valor.ToString().Trim();
            if (string.IsNullOrEmpty(texto) || texto == "0" || texto == "00000000")
                return string.Empty;

            return texto;
        }

        private static int LeerEntero(object valor)
        {
            if (valor == null || valor == DBNull.Value)
                return 0;

            int resultado;
            if (int.TryParse(valor.ToString().Trim(), out resultado))
                return resultado;

            decimal dec;
            if (decimal.TryParse(valor.ToString().Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out dec))
                return Convert.ToInt32(dec);

            return 0;
        }

        private static short LeerEnteroCorto(object valor)
        {
            int num = LeerEntero(valor);
            if (num < short.MinValue || num > short.MaxValue)
                return 0;
            return Convert.ToInt16(num);
        }

        private static string NormalizarFechaYYYYMMDD(string fecha)
        {
            if (string.IsNullOrWhiteSpace(fecha))
                return string.Empty;

            string limpia = fecha.Trim().Replace("-", "").Replace("/", "");
            if (limpia == "0" || limpia == "00000000")
                return string.Empty;

            return limpia;
        }

        private static bool EsTipoNumerico(DbType dbType)
        {
            return dbType == DbType.Decimal ||
                   dbType == DbType.Int16 ||
                   dbType == DbType.Int32 ||
                   dbType == DbType.Int64 ||
                   dbType == DbType.Double ||
                   dbType == DbType.Single ||
                   dbType == DbType.VarNumeric ||
                   dbType == DbType.Currency ||
                   dbType == DbType.Byte ||
                   dbType == DbType.UInt16 ||
                   dbType == DbType.UInt32 ||
                   dbType == DbType.UInt64;
        }

        private static void AsignarParametroEstadoPoliza(iDB2Command cmd, string nombre, bool anulado)
        {
            iDB2Parameter param = cmd.Parameters[nombre];
            if (EsTipoNumerico(param.DbType))
            {
                param.Value = anulado ? 0 : 1;
            }
            else if (param.Size == 1)
            {
                param.Value = anulado ? "I" : "A";
            }
            else if (param.Size == 2)
            {
                param.Value = anulado ? "AN" : "AC";
            }
            else
            {
                string val = anulado ? "ANULADO" : "ACTIVO";
                if (param.Size > 0 && val.Length > param.Size)
                    val = val.Substring(0, param.Size);
                param.Value = val;
            }
        }

        private static void AsignarParametroEstadoImpresion(iDB2Command cmd, string nombre, bool impreso)
        {
            iDB2Parameter param = cmd.Parameters[nombre];
            if (EsTipoNumerico(param.DbType))
            {
                param.Value = impreso ? 1 : 0;
            }
            else if (param.Size == 1)
            {
                param.Value = impreso ? "S" : "N";
            }
            else if (param.Size == 2)
            {
                param.Value = impreso ? "SI" : "NO";
            }
            else
            {
                string val = impreso ? "IMPRESO" : "PENDIENTE";
                if (param.Size > 0 && val.Length > param.Size)
                    val = val.Substring(0, param.Size);
                param.Value = val;
            }
        }

        private static void AsignarParametroTexto(iDB2Command cmd, string nombre, string valor)
        {
            iDB2Parameter param = cmd.Parameters[nombre];
            string texto = (valor ?? string.Empty).Trim();
            if (param.Size > 0 && texto.Length > param.Size)
            {
                texto = texto.Substring(0, param.Size);
            }
            param.Value = texto;
        }

        private static void AsignarParametroEntero(iDB2Command cmd, string nombre, int valor)
        {
            iDB2Parameter param = cmd.Parameters[nombre];
            if (EsTipoNumerico(param.DbType))
            {
                param.Value = valor;
            }
            else
            {
                param.Value = valor.ToString(CultureInfo.InvariantCulture);
            }
        }

        private static void AsignarParametroNumeroOTexto(iDB2Command cmd, string nombre, string valor)
        {
            iDB2Parameter param = cmd.Parameters[nombre];
            string texto = (valor ?? string.Empty).Trim();
            if (EsTipoNumerico(param.DbType))
            {
                decimal num;
                if (!string.IsNullOrEmpty(texto) && decimal.TryParse(texto.Replace(",", "."), NumberStyles.Any, CultureInfo.InvariantCulture, out num))
                    param.Value = num;
                else
                    param.Value = 0;
            }
            else
            {
                if (param.Size > 0 && texto.Length > param.Size)
                    texto = texto.Substring(0, param.Size);
                param.Value = texto;
            }
        }

        private static void AsignarParametroFecha(iDB2Command cmd, string nombre, string valorFecha)
        {
            iDB2Parameter param = cmd.Parameters[nombre];
            string fechaLimpia = NormalizarFechaYYYYMMDD(valorFecha);

            if (EsTipoNumerico(param.DbType))
            {
                decimal numFecha;
                if (!string.IsNullOrEmpty(fechaLimpia) && decimal.TryParse(fechaLimpia, out numFecha))
                    param.Value = numFecha;
                else
                    param.Value = 0;
            }
            else if (param.DbType == DbType.Date || param.DbType == DbType.DateTime)
            {
                DateTime dt;
                if (!string.IsNullOrEmpty(fechaLimpia) && DateTime.TryParseExact(fechaLimpia, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out dt))
                    param.Value = dt;
                else
                    param.Value = DBNull.Value;
            }
            else
            {
                if (param.Size > 0 && fechaLimpia.Length > param.Size)
                    fechaLimpia = fechaLimpia.Substring(0, param.Size);
                param.Value = fechaLimpia;
            }
        }

        private static void AsignarParametroHora(iDB2Command cmd, string nombre, string valorHora)
        {
            iDB2Parameter param = cmd.Parameters[nombre];
            string hora = (valorHora ?? string.Empty).Trim();
            string horaDigitos = hora.Replace(":", "");

            if (EsTipoNumerico(param.DbType))
            {
                decimal numHora;
                if (!string.IsNullOrEmpty(horaDigitos) && decimal.TryParse(horaDigitos, out numHora))
                    param.Value = numHora;
                else
                    param.Value = 0;
            }
            else if (param.DbType == DbType.Time)
            {
                TimeSpan ts;
                if (!string.IsNullOrEmpty(hora) && TimeSpan.TryParse(hora, out ts))
                    param.Value = ts;
                else
                    param.Value = TimeSpan.Zero;
            }
            else
            {
                string valorFinal = (param.Size > 0 && param.Size <= 6) ? horaDigitos : hora;
                if (param.Size > 0 && valorFinal.Length > param.Size)
                    valorFinal = valorFinal.Substring(0, param.Size);
                param.Value = valorFinal;
            }
        }
    }
}
