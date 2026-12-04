using CapaDatos;
using CapaModelo;
using iTextSharp.text;
using iTextSharp.text.pdf;
using SistemaIntegradoGestion.Utilitarios;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace SistemaIntegradoGestion.Controllers
{
    public class AeronaveComponenteController : Controller
    {
        /// <summary>
        /// cambio por github
        /// </summary>
        private static tbUsuario SesionUsuario;
        // GET: SolicitarModificaciones
        public ActionResult AfectacionPresupuestaria()
        {
            if (Session["Usuario"] == null)
                return RedirectToAction("login", "Login");

            return View();
        }

        /// <summary>
        /// Accion gf
        /// </summary>
        /// <returns></returns>
        public ActionResult AsignacionRecursos()
        {
            if (Session["Usuario"] == null)
                return RedirectToAction("login", "Login");

            return View();
        }
        public ActionResult ListadoMatriculas()
        {
            if (Session["Usuario"] == null)
                return RedirectToAction("login", "Login");


            List<tbAeronavesComponentes> listado = new List<tbAeronavesComponentes>();
            SesionUsuario = (tbUsuario)Session["Usuario"];
            var oSistema = CD_Sistema.Instancia.GetFechaHoraSistema();
            // string cAnio = oSistema.FechaSistema.Substring(0, 4);
            listado = CD_AeronaveComponentes.Instancia.DetalleDocumentos();// SolicitudModificacionReprogramacionSoloPOA(cAnio, SesionUsuario.CodigoSubsistema, "MDP");
            return View(listado);
        }


        [HttpPost]
        public ActionResult ListadoMatriculas(string Matricula)
        {
            if (Session["Usuario"] == null)
                return RedirectToAction("login", "Login");


            List<tbAeronavesComponentes> listado = new List<tbAeronavesComponentes>();
            SesionUsuario = (tbUsuario)Session["Usuario"];
            var oSistema = CD_Sistema.Instancia.GetFechaHoraSistema();
            if (Matricula != "")
            {
                listado = CD_AeronaveComponentes.Instancia.DetalleDocumentosMatricula(Matricula);
            }
            else
            {
                listado = CD_AeronaveComponentes.Instancia.DetalleDocumentos();
            }
            
            
            return View(listado);
        }



        [HttpGet]
        public JsonResult CargaDetalleAeronave(string Aeronave)
        {
            Aeronave = Aeronave.ToUpper().TrimStart().TrimEnd();

            tbAeronavesComponentes DetalleDepsoito = new tbAeronavesComponentes();

            if (Session["Usuario"] == null)
                return Json(DetalleDepsoito, JsonRequestBehavior.AllowGet);

            try
            {
                if (Aeronave != "")
                {
                    DetalleDepsoito = CD_AeronaveComponentes.Instancia.DetalleDocumentosClave(Aeronave);
                    //  CD_AeronaveComponentes.Instancia.ImprimeDocumento(Aeronave);
                  
                    return Json(DetalleDepsoito, JsonRequestBehavior.AllowGet);
                }
                else
                    return Json(DetalleDepsoito, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(DetalleDepsoito, JsonRequestBehavior.AllowGet);
                throw ex;
            }

        }

        public ActionResult DescargaPdf(string Aeronave)
        {
            Aeronave = Aeronave.Trim();
          
                CD_AeronaveComponentes.Instancia.ImprimeDocumento(Aeronave);


                string remoteUri = @"\\172.20.19.55\Aeronaves\aeronave_" + Aeronave.Trim() + ".pdf";
                //string remoteUri = @"\\172.20.19.55\TransitoAereo\ITS_" + Lugar.Trim() + "_" + Dependencia.Trim() + "_" + Turno.Trim() + "_" + Fechaelab + ".pdf";
                string fileName = "aeronave_" + Aeronave.Trim() + ".pdf";


            byte[] fileBytes = GetFile(remoteUri);
                return File(fileBytes, System.Net.Mime.MediaTypeNames.Application.Octet, fileName);
            
        }

        byte[] GetFile(string s)
        {
            System.IO.FileStream fs = System.IO.File.OpenRead(s);
            byte[] data = new byte[fs.Length];
            int br = fs.Read(data, 0, data.Length);
            if (br != fs.Length)
                throw new System.IO.IOException(s);
            return data;
        }




        public ActionResult ObtenerArchivos(string matricula)
        {
            // Combinamos la ruta base con la matrÃ­cula (ajusta segÃºn tu estructura de carpetas)
            string folderPath = Path.Combine(@"\\172.20.19.55\DocumentosAeronave\"+ matricula);

            if (Directory.Exists(folderPath))
            {
                // Obtiene las rutas completas de todos los archivos
                string[] files = Directory.GetFiles(folderPath);

                // Solo los nombres de los archivos para mostrar en la vista
                var fileNames = files.Select(f => Path.GetFileName(f)).ToList();

                return Json(fileNames, JsonRequestBehavior.AllowGet);
            }

            return HttpNotFound("El directorio no existe.");
        }


        public ActionResult DescargaDcto(string matricula, string archivo)
        {
            matricula = matricula.Trim().ToUpper();

            string basePath = @"\\172.20.19.55\DocumentosAeronave\";
            string fullPath = Path.Combine(basePath, matricula, archivo);

            if (!System.IO.File.Exists(fullPath))
                return HttpNotFound("Archivo no encontrado");

            byte[] fileBytes = System.IO.File.ReadAllBytes(fullPath);

            return File(fileBytes,
                        System.Net.Mime.MediaTypeNames.Application.Octet,
                        archivo);
        }

        //[HttpPost]
        //public JsonResult ActualizarMatricula(tbActualizacionMatriculas modalMatricula)
        //{
        //    bool respuesta = false;
        //    string message = string.Empty;
        //    try
        //    {
        //        var ousuario = (tbUsuario)Session["Usuario"];
        //        modalMatricula.UsuarioModificacion = ousuario.CodigoUsuario;
        //        respuesta = CD_ActualizacionMatriculas.Instancia.ActualizarDatosMatricula(modalMatricula);

        //        //respuesta = CD_TalentoHumano.Instancia.MaestroPersonalActualizarDatosAdicionales(modalMatricula);
        //        if (respuesta)
        //            message = "El registro se grabo correctamente";
        //        else
        //            message = "No se puedo guardar el registro";
        //    }
        //    catch (Exception ex)
        //    {
        //        respuesta = false;
        //        message = "Error. " + ex.Message;
        //    }

        //    return Json(new { Success = respuesta, Message = message }, JsonRequestBehavior.AllowGet);


        //}


        [HttpPost]
        public JsonResult ActualizarMatricula(tbActualizacionMatriculas modalMatricula)
        {
            bool respuesta = false;
            string message = string.Empty;
            try
            {
                var ousuario = (tbUsuario)Session["Usuario"];
                modalMatricula.UsuarioModificacion = ousuario.CodigoUsuario;

                respuesta = CD_ActualizacionMatriculas.Instancia.ActualizarDatosMatricula(modalMatricula);
                respuesta = CD_ActualizacionMatriculas.Instancia.ActualizarDatosMatricula550(modalMatricula);

                if (respuesta)
                    message = "âœ… El registro se guardÃ³ correctamente.";
                else
                    message = "âš ï¸ No se pudo guardar el registro.";
            }
            catch (Exception ex)
            {
                respuesta = false;
                message = "âŒ Error: " + ex.Message;
            }

            return Json(new { Success = respuesta, Message = message }, JsonRequestBehavior.AllowGet);
        }

        // ============================================================
        // MÓDULO DE PÓLIZA DE SEGURO Y PILOTOS (OPPAR5 / OPPAR6)
        // ============================================================

        private string ObtenerCorreoUsuarioSesion(tbUsuario ousuario)
        {
            if (ousuario == null)
                return string.Empty;
            if (!string.IsNullOrWhiteSpace(ousuario.CorreoUsuario))
                return ousuario.CorreoUsuario.Trim();
            if (!string.IsNullOrWhiteSpace(ousuario.Correo))
                return ousuario.Correo.Trim();
            return string.Empty;
        }

        [HttpGet]
        public ActionResult PolizaSeguro(string matricula)
        {
            if (Session["Usuario"] == null)
                return RedirectToAction("login", "Login");

            string matriculaLimpia = (matricula ?? string.Empty).Trim().ToUpper();
            if (string.IsNullOrEmpty(matriculaLimpia))
                return RedirectToAction("ListadoMatriculas");

            var oSistema = CD_Sistema.Instancia.GetFechaHoraSistema();
            string fechaHoy = (oSistema != null && !string.IsNullOrWhiteSpace(oSistema.FechaSistema))
                ? oSistema.FechaSistema.Trim()
                : DateTime.Now.ToString("yyyyMMdd");

            var ousuario = (tbUsuario)Session["Usuario"];
            string correoUsuario = ObtenerCorreoUsuarioSesion(ousuario);
            string nombreCompania = CD_PolizaSeguro.Instancia.ObtenerNombreCompaniaPorMatricula(matriculaLimpia);

            tbPolizaSeguro modelo = new tbPolizaSeguro();
            modelo.CodigoPais_Matricula = matriculaLimpia;
            modelo.FECHA_REGISTRO = fechaHoy;
            modelo.INCLUYE_INSTRUCCION = "N";
            modelo.CORREO = correoUsuario;
            modelo.NOMBRE_COMPANIA = nombreCompania;

            ViewBag.Matricula = matriculaLimpia;
            ViewBag.FechaHoy = fechaHoy;
            ViewBag.CorreoUsuario = correoUsuario;
            ViewBag.NombreCompania = nombreCompania;

            return View(modelo);
        }

        [HttpGet]
        public JsonResult ListarPolizasPorMatricula(string matricula)
        {
            if (Session["Usuario"] == null)
                return Json(new { Success = false, Message = "La sesión ha caducado. Inicie sesión nuevamente." }, JsonRequestBehavior.AllowGet);

            try
            {
                string matriculaLimpia = (matricula ?? string.Empty).Trim().ToUpper();
                List<tbPolizaSeguro> lista = CD_PolizaSeguro.Instancia.ListarPolizasPorMatricula(matriculaLimpia);
                if (lista != null)
                {
                    foreach (tbPolizaSeguro item in lista)
                    {
                        string rutaTemp;
                        string nombreTemp;
                        item.DOCUMENTO_FIRMADO = PolizaTienePdfFirmado(item, out rutaTemp, out nombreTemp);
                    }
                }
                return Json(new { Success = true, Data = lista }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { Success = false, Message = "Error al consultar pólizas: " + ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpGet]
        public JsonResult ObtenerPolizaSeguro(string matricula, int numeroCertificado = 0, string fechaRegistro = "")
        {
            if (Session["Usuario"] == null)
                return Json(new { Success = false, Message = "La sesión ha caducado. Inicie sesión nuevamente." }, JsonRequestBehavior.AllowGet);

            try
            {
                tbPolizaSeguro poliza = CD_PolizaSeguro.Instancia.ObtenerPoliza(matricula, numeroCertificado, fechaRegistro);
                if (poliza == null)
                    return Json(new { Success = false, Message = "No se encontró la póliza seleccionada." }, JsonRequestBehavior.AllowGet);

                string rutaTemp;
                string nombreTemp;
                poliza.DOCUMENTO_FIRMADO = PolizaTienePdfFirmado(poliza, out rutaTemp, out nombreTemp);

                return Json(new { Success = true, Data = poliza }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { Success = false, Message = "Error al obtener detalle de póliza: " + ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpPost]
        public JsonResult GuardarPolizaSeguro(tbPolizaSeguro poliza, bool esEdicion = false, string fechaRegistroOriginal = "")
        {
            if (Session["Usuario"] == null)
                return Json(new { Success = false, Message = "La sesión ha caducado. Inicie sesión nuevamente." });

            try
            {
                if (poliza == null)
                    return Json(new { Success = false, Message = "No se recibieron los datos de la póliza." });

                if (string.IsNullOrWhiteSpace(poliza.CodigoPais_Matricula))
                    return Json(new { Success = false, Message = "La matrícula de la aeronave es obligatoria." });

                if (string.IsNullOrWhiteSpace(poliza.FECHA_REGISTRO))
                    return Json(new { Success = false, Message = "La fecha de registro es obligatoria." });

                bool tieneDatos =
                    !string.IsNullOrWhiteSpace(poliza.FECHA_DESDE_RESPONSABILIDAD_CIVIL) ||
                    !string.IsNullOrWhiteSpace(poliza.FECHA_HASTA_RESPONSABILIDAD_CIVL) ||
                    !string.IsNullOrWhiteSpace(poliza.FECHA_DESDE_PERDIDA_LICENCIA) ||
                    !string.IsNullOrWhiteSpace(poliza.FECHA_HASTA_PERDIDA_LICENCIA) ||
                    !string.IsNullOrWhiteSpace(poliza.FECHA_DESDE_ACCIDENTE_PERSONAL) ||
                    !string.IsNullOrWhiteSpace(poliza.FECHA_HASTA_ACCIDENTE_PERSONAL) ||
                    !string.IsNullOrWhiteSpace(poliza.FECHA_DESDE_MUERTE_NATURAL) ||
                    !string.IsNullOrWhiteSpace(poliza.FECHA_HASTA_MUERTE_NATURAL) ||
                    !string.IsNullOrWhiteSpace(poliza.FECHA_DESDE_GASTOS_MEDICOS) ||
                    !string.IsNullOrWhiteSpace(poliza.FECHA_HASTA_GASTOS_MEDICOS) ||
                    !string.IsNullOrWhiteSpace(poliza.FECHA_DESDE_CAUCION) ||
                    !string.IsNullOrWhiteSpace(poliza.FECHA_HASTA_CAUCION) ||
                    !string.IsNullOrWhiteSpace(poliza.PERMISO_OPERACION) ||
                    !string.IsNullOrWhiteSpace(poliza.OBSERVACION) ||
                    !string.IsNullOrWhiteSpace(poliza.CORREO) ||
                    poliza.NLIBRAS > 0 ||
                    poliza.PASAJEROS > 0 ||
                    poliza.TRIPULACION > 0 ||
                    (poliza.ListaPilotos != null && poliza.ListaPilotos.Count > 0);

                if (!tieneDatos)
                    return Json(new { Success = false, Message = "No se puede guardar una póliza en blanco. Ingrese al menos una fecha de cobertura o información de la póliza." });

                var ousuario = (tbUsuario)Session["Usuario"];
                string usuario = ousuario != null ? ousuario.CodigoUsuario : string.Empty;
                string correoUsuario = ObtenerCorreoUsuarioSesion(ousuario);

                // El correo electrónico viene del usuario que crea la póliza
                if (!esEdicion || string.IsNullOrWhiteSpace(poliza.CORREO))
                {
                    poliza.CORREO = correoUsuario;
                }

                // Observación siempre en mayúsculas
                poliza.OBSERVACION = (poliza.OBSERVACION ?? string.Empty).Trim().ToUpper();

                int numeroCertificadoResultante;
                bool guardado = CD_PolizaSeguro.Instancia.GuardarPoliza(poliza, usuario, esEdicion, fechaRegistroOriginal, out numeroCertificadoResultante);
                if (guardado)
                {
                    string msg = esEdicion
                        ? "La póliza de seguro N° " + numeroCertificadoResultante + " y sus pilotos se actualizaron correctamente."
                        : "La nueva póliza de seguro N° " + numeroCertificadoResultante + " y sus pilotos se registraron correctamente.";
                    return Json(new { Success = true, Message = msg, NumeroCertificado = numeroCertificadoResultante });
                }
                else
                {
                    return Json(new { Success = false, Message = "No se pudo guardar la póliza de seguro." });
                }
            }
            catch (Exception ex)
            {
                return Json(new { Success = false, Message = "Error al guardar la póliza: " + ex.Message });
            }
        }

        [HttpPost]
        public JsonResult AnularPolizaSeguro(string matricula, int numeroCertificado = 0, string fechaRegistro = "", string observacionAnulacion = "")
        {
            if (Session["Usuario"] == null)
                return Json(new { Success = false, Message = "La sesión ha caducado. Inicie sesión nuevamente." });

            try
            {
                if (string.IsNullOrWhiteSpace(observacionAnulacion))
                    return Json(new { Success = false, Message = "Debe ingresar el motivo u observación por el cual se anula la póliza." });

                var ousuario = (tbUsuario)Session["Usuario"];
                string usuario = ousuario != null ? ousuario.CodigoUsuario : string.Empty;

                bool anulado = CD_PolizaSeguro.Instancia.AnularPoliza(matricula, numeroCertificado, fechaRegistro, observacionAnulacion.Trim().ToUpper(), usuario);
                if (anulado)
                    return Json(new { Success = true, Message = "La póliza de seguro fue anulada correctamente." });
                else
                    return Json(new { Success = false, Message = "No se pudo anular la póliza seleccionada." });
            }
            catch (Exception ex)
            {
                return Json(new { Success = false, Message = "Error al anular la póliza: " + ex.Message });
            }
        }

        [HttpGet]
        public JsonResult VerificarFirmaElectronicaPoliza()
        {
            if (Session["Usuario"] == null)
                return Json(new { Success = false, Message = "La sesión ha caducado. Inicie sesión nuevamente." }, JsonRequestBehavior.AllowGet);

            var ousuario = (tbUsuario)Session["Usuario"];
            ResultadoVerificacionCertificado verif = DocumentoFirmadoFirmaElectronica.Instancia.VerificarCertificadoUsuario(ousuario);
            return Json(new
            {
                Success = true,
                TieneCertificadoValido = verif.TieneCertificadoValido,
                NombreArchivoCertificado = verif.NombreArchivoCertificado ?? string.Empty,
                FechaVencimiento = verif.FechaVencimiento ?? string.Empty,
                Mensaje = verif.Mensaje ?? string.Empty
            }, JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        public ActionResult ImprimirPolizaSeguroFirmada(
            string matricula,
            int numeroCertificado = 0,
            string fechaRegistro = "",
            bool usarCertificadoSistema = true,
            HttpPostedFileBase archivoCertificado = null,
            string claveCertificado = "")
        {
            if (Session["Usuario"] == null)
                return Json(new { Success = false, Message = "La sesión ha caducado. Inicie sesión nuevamente." });

            try
            {
                tbPolizaSeguro poliza = CD_PolizaSeguro.Instancia.ObtenerPoliza(matricula, numeroCertificado, fechaRegistro);
                if (poliza == null)
                    return Json(new { Success = false, Message = "No se encontró la póliza solicitada." });

                if (CD_PolizaSeguro.EsEstadoAnulado(poliza.ESTADO))
                    return Json(new { Success = false, Message = "No se puede imprimir ni firmar una póliza que se encuentra anulada." });

                // Si ya está impresa y el PDF firmado existe en disco, devolverlo directamente sin volver a firmar
                string rutaExistente;
                string nombreExistente;
                if (PolizaTienePdfFirmado(poliza, out rutaExistente, out nombreExistente))
                {
                    byte[] pdfExistente = System.IO.File.ReadAllBytes(rutaExistente);
                    Response.AppendHeader("Content-Disposition", "inline; filename=" + nombreExistente);
                    Response.AppendHeader("X-Nombre-Archivo", nombreExistente);
                    return File(pdfExistente, "application/pdf");
                }

                var ousuario = (tbUsuario)Session["Usuario"];
                byte[] pdfSinFirma = GenerarPdfPolizaSeguro(poliza);

                string nombreFirmante;
                string mensajeError;
                byte[] pdfFirmado;

                if (usarCertificadoSistema)
                {
                    pdfFirmado = DocumentoFirmadoFirmaElectronica.Instancia.FirmarPolizaSeguroConCertificadoSistema(
                        pdfSinFirma, ousuario, poliza, out nombreFirmante, out mensajeError);
                }
                else
                {
                    if (archivoCertificado == null || archivoCertificado.ContentLength <= 0)
                        return Json(new { Success = false, Message = "Debe seleccionar un archivo de firma electrónica (.p12 o .pfx)." });

                    string ext = Path.GetExtension(archivoCertificado.FileName ?? string.Empty).ToLower();
                    if (ext != ".p12" && ext != ".pfx")
                        return Json(new { Success = false, Message = "El archivo seleccionado debe tener extensión .p12 o .pfx." });

                    pdfFirmado = DocumentoFirmadoFirmaElectronica.Instancia.FirmarPolizaSeguroConArchivoP12(
                        pdfSinFirma, archivoCertificado.InputStream, claveCertificado, ousuario, poliza, out nombreFirmante, out mensajeError);
                }

                if (pdfFirmado == null || pdfFirmado.Length == 0)
                    return Json(new { Success = false, Message = string.IsNullOrWhiteSpace(mensajeError) ? "No se pudo firmar electrónicamente el documento." : mensajeError });

                string nombreArchivo;
                FinalizarImpresionPolizaFirmada(poliza, ousuario, pdfFirmado, out nombreArchivo);

                Response.AppendHeader("Content-Disposition", "inline; filename=" + nombreArchivo);
                Response.AppendHeader("X-Nombre-Archivo", nombreArchivo);
                return File(pdfFirmado, "application/pdf");
            }
            catch (Exception ex)
            {
                return Json(new { Success = false, Message = "Error al firmar e imprimir la póliza: " + ex.Message });
            }
        }

        [HttpGet]
        public ActionResult ImprimirPolizaSeguro(string matricula, int numeroCertificado = 0, string fechaRegistro = "")
        {
            if (Session["Usuario"] == null)
                return RedirectToAction("login", "Login");

            tbPolizaSeguro poliza = CD_PolizaSeguro.Instancia.ObtenerPoliza(matricula, numeroCertificado, fechaRegistro);
            if (poliza == null)
                return HttpNotFound("No se encontró la póliza solicitada.");

            if (CD_PolizaSeguro.EsEstadoAnulado(poliza.ESTADO))
                return new HttpStatusCodeResult(400, "No se puede imprimir una póliza que se encuentra anulada.");

            // Si el documento ya está impreso y firmado electrónicamente, abrir directamente el PDF existente
            string rutaExistente;
            string nombreExistente;
            if (PolizaTienePdfFirmado(poliza, out rutaExistente, out nombreExistente))
            {
                byte[] pdfExistente = System.IO.File.ReadAllBytes(rutaExistente);
                Response.AppendHeader("Content-Disposition", "inline; filename=" + nombreExistente);
                return File(pdfExistente, "application/pdf");
            }

            var ousuario = (tbUsuario)Session["Usuario"];
            byte[] pdfSinFirma = GenerarPdfPolizaSeguro(poliza);

            string nombreFirmante;
            string mensajeError;
            byte[] pdfFirmado = DocumentoFirmadoFirmaElectronica.Instancia.FirmarPolizaSeguroConCertificadoSistema(
                pdfSinFirma, ousuario, poliza, out nombreFirmante, out mensajeError);

            if (pdfFirmado == null || pdfFirmado.Length == 0)
                return new HttpStatusCodeResult(400, string.IsNullOrWhiteSpace(mensajeError) ? "No se pudo firmar electrónicamente el documento." : mensajeError);

            string nombreArchivo;
            FinalizarImpresionPolizaFirmada(poliza, ousuario, pdfFirmado, out nombreArchivo);

            Response.AppendHeader("Content-Disposition", "inline; filename=" + nombreArchivo);
            return File(pdfFirmado, "application/pdf");
        }

        private string ObtenerRutaPdfPoliza(tbPolizaSeguro poliza, out string nombreArchivo)
        {
            nombreArchivo = string.Format("Poliza_{0}_Cert{1}.pdf",
                (poliza.CodigoPais_Matricula ?? "AERONAVE").Trim(),
                poliza.NUMEROCERTIFICADO > 0 ? poliza.NUMEROCERTIFICADO.ToString() : poliza.FECHA_REGISTRO);
            return Path.Combine(@"C:\PolizaSeguros", nombreArchivo);
        }

        private bool PolizaTienePdfFirmado(tbPolizaSeguro poliza, out string rutaArchivo, out string nombreArchivo)
        {
            rutaArchivo = string.Empty;
            nombreArchivo = string.Empty;
            if (poliza == null || !CD_PolizaSeguro.EsEstadoImpreso(poliza.ESTADOEMPRESION))
                return false;

            rutaArchivo = ObtenerRutaPdfPoliza(poliza, out nombreArchivo);
            return System.IO.File.Exists(rutaArchivo)
                && DocumentoFirmadoFirmaElectronica.Instancia.PdfTieneFirmaElectronica(rutaArchivo);
        }

        private void FinalizarImpresionPolizaFirmada(tbPolizaSeguro poliza, tbUsuario ousuario, byte[] pdfFirmado, out string nombreArchivo)
        {
            string usuario = ousuario != null ? ousuario.CodigoUsuario : string.Empty;

            // Almacenar el PDF firmado electrónicamente en C:\PolizaSeguros
            string carpetaPolizas = @"C:\PolizaSeguros";
            if (!Directory.Exists(carpetaPolizas))
            {
                Directory.CreateDirectory(carpetaPolizas);
            }
            string rutaArchivo = ObtenerRutaPdfPoliza(poliza, out nombreArchivo);
            System.IO.File.WriteAllBytes(rutaArchivo, pdfFirmado);

            // Marcar como impresa en OPPAR5 (OPPES4) solo después de firmar y guardar correctamente
            if (!CD_PolizaSeguro.EsEstadoImpreso(poliza.ESTADOEMPRESION))
            {
                CD_PolizaSeguro.Instancia.MarcarPolizaImpresa(poliza.CodigoPais_Matricula, poliza.NUMEROCERTIFICADO, poliza.FECHA_REGISTRO, usuario);
                poliza.ESTADOEMPRESION = "IMPRESO";
            }

            // Enviar correo electrónico con la póliza firmada adjunta
            string correoDestino = !string.IsNullOrWhiteSpace(poliza.CORREO)
                ? poliza.CORREO.Trim()
                : ObtenerCorreoUsuarioSesion(ousuario);
            if (!string.IsNullOrWhiteSpace(correoDestino))
            {
                try
                {
                    CD_PolizaSeguro.Instancia.EnviarCorreoPoliza(poliza, correoDestino, pdfFirmado, nombreArchivo);
                }
                catch { }
            }
        }

        private string FormatearFechaPdf(string yyyymmdd)
        {
            if (string.IsNullOrWhiteSpace(yyyymmdd))
                return "-";
            string limpia = yyyymmdd.Trim();
            if (limpia.Length == 8 && limpia != "00000000")
                return limpia.Substring(0, 4) + "-" + limpia.Substring(4, 2) + "-" + limpia.Substring(6, 2);
            return limpia;
        }

        private byte[] GenerarPdfPolizaSeguro(tbPolizaSeguro poliza)
        {
            using (MemoryStream ms = new MemoryStream())
            {
                Document doc = new Document(PageSize.A4, 36, 36, 36, 125);
                PdfWriter.GetInstance(doc, ms);
                doc.Open();

                BaseColor colorPrimario = new BaseColor(15, 76, 129);
                BaseColor colorFondoClaro = new BaseColor(244, 247, 250);
                BaseColor colorBorde = new BaseColor(206, 212, 218);
                BaseColor colorRojo = new BaseColor(198, 40, 40);

                Font fTituloInst = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 13, colorPrimario);
                Font fSubtitulo = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 11, BaseColor.DARK_GRAY);
                Font fSeccion = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 9.5f, BaseColor.WHITE);
                Font fLabel = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 8.5f, BaseColor.DARK_GRAY);
                Font fValor = FontFactory.GetFont(FontFactory.HELVETICA, 8.5f, BaseColor.BLACK);
                Font fSmall = FontFactory.GetFont(FontFactory.HELVETICA, 7.5f, BaseColor.GRAY);
                Font fAlerta = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10, colorRojo);

                // Encabezado Institucional
                PdfPTable tblHeader = new PdfPTable(2);
                tblHeader.WidthPercentage = 100;
                tblHeader.SetWidths(new float[] { 20f, 80f });
                tblHeader.SpacingAfter = 12f;

                PdfPCell cellLogo = new PdfPCell { Border = Rectangle.NO_BORDER, VerticalAlignment = Element.ALIGN_MIDDLE };
                try
                {
                    string rutaLogo = Server.MapPath("~/Content/imganes/logodgac.jpg");
                    if (System.IO.File.Exists(rutaLogo))
                    {
                        Image logo = Image.GetInstance(rutaLogo);
                        logo.ScaleToFit(75f, 55f);
                        cellLogo.AddElement(logo);
                    }
                }
                catch { }
                tblHeader.AddCell(cellLogo);

                PdfPCell cellTitulos = new PdfPCell { Border = Rectangle.NO_BORDER, VerticalAlignment = Element.ALIGN_MIDDLE };
                cellTitulos.AddElement(new Paragraph("DIRECCIÓN GENERAL DE AVIACIÓN CIVIL", fTituloInst));
                cellTitulos.AddElement(new Paragraph("CERTIFICADO DE REGISTRO DE PÓLIZA DE SEGURO", fSubtitulo));
                cellTitulos.AddElement(new Paragraph("Fecha de impresión: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"), fSmall));
                tblHeader.AddCell(cellTitulos);
                doc.Add(tblHeader);

                // Banner si la póliza está anulada
                if (CD_PolizaSeguro.EsEstadoAnulado(poliza.ESTADO))
                {
                    PdfPTable tblAnul = new PdfPTable(1);
                    tblAnul.WidthPercentage = 100;
                    tblAnul.SpacingAfter = 10f;
                    PdfPCell cAnul = new PdfPCell();
                    cAnul.BackgroundColor = new BaseColor(255, 235, 238);
                    cAnul.BorderColor = colorRojo;
                    cAnul.Padding = 8f;
                    cAnul.AddElement(new Paragraph("DOCUMENTO ANULADO", fAlerta));
                    cAnul.AddElement(new Paragraph("Motivo de anulación: " + (poliza.OBSERVACIONANULACION ?? "-"), fValor));
                    tblAnul.AddCell(cAnul);
                    doc.Add(tblAnul);
                }

                // Helper local de celda
                Func<string, bool, PdfPCell> crearCelda = (texto, esEncabezado) =>
                {
                    PdfPCell c = new PdfPCell(new Phrase(texto ?? "-", esEncabezado ? fLabel : fValor));
                    c.BorderColor = colorBorde;
                    c.Padding = 5f;
                    if (esEncabezado) c.BackgroundColor = colorFondoClaro;
                    return c;
                };

                Action<string> agregarTituloSeccion = (titulo) =>
                {
                    PdfPTable tSec = new PdfPTable(1);
                    tSec.WidthPercentage = 100;
                    tSec.SpacingBefore = 6f;
                    tSec.SpacingAfter = 4f;
                    PdfPCell cSec = new PdfPCell(new Phrase(titulo, fSeccion));
                    cSec.BackgroundColor = colorPrimario;
                    cSec.Border = Rectangle.NO_BORDER;
                    cSec.Padding = 5f;
                    tSec.AddCell(cSec);
                    doc.Add(tSec);
                };

                // SECCIÓN 1: DATOS GENERALES
                agregarTituloSeccion("1. DATOS GENERALES DE LA PÓLIZA");
                PdfPTable tblGen = new PdfPTable(4);
                tblGen.WidthPercentage = 100;
                tblGen.SetWidths(new float[] { 22f, 28f, 22f, 28f });

                tblGen.AddCell(crearCelda("N° Certificado:", true));
                tblGen.AddCell(crearCelda(poliza.NUMEROCERTIFICADO > 0 ? poliza.NUMEROCERTIFICADO.ToString() : "-", false));
                tblGen.AddCell(crearCelda("Matrícula Aeronave:", true));
                tblGen.AddCell(crearCelda(poliza.CodigoPais_Matricula, false));

                PdfPCell cCiaLbl = crearCelda("Compañía:", true);
                PdfPCell cCiaVal = crearCelda(string.IsNullOrWhiteSpace(poliza.NOMBRE_COMPANIA) ? "-" : poliza.NOMBRE_COMPANIA, false);
                cCiaVal.Colspan = 3;
                tblGen.AddCell(cCiaLbl);
                tblGen.AddCell(cCiaVal);

                tblGen.AddCell(crearCelda("Fecha de Registro:", true));
                tblGen.AddCell(crearCelda(FormatearFechaPdf(poliza.FECHA_REGISTRO), false));
                tblGen.AddCell(crearCelda("Estado:", true));
                tblGen.AddCell(crearCelda(CD_PolizaSeguro.EsEstadoAnulado(poliza.ESTADO) ? "ANULADA" : "ACTIVA", false));

                tblGen.AddCell(crearCelda("Permiso Operación:", true));
                tblGen.AddCell(crearCelda(string.IsNullOrWhiteSpace(poliza.PERMISO_OPERACION) ? "-" : poliza.PERMISO_OPERACION, false));
                tblGen.AddCell(crearCelda("Correo:", true));
                tblGen.AddCell(crearCelda(string.IsNullOrWhiteSpace(poliza.CORREO) ? "-" : poliza.CORREO, false));

                tblGen.AddCell(crearCelda("Nibras (N. Libras):", true));
                tblGen.AddCell(crearCelda(poliza.NLIBRAS.ToString(), false));
                tblGen.AddCell(crearCelda("Pasajeros:", true));
                tblGen.AddCell(crearCelda(poliza.PASAJEROS.ToString(), false));

                tblGen.AddCell(crearCelda("Tripulación:", true));
                tblGen.AddCell(crearCelda(poliza.TRIPULACION.ToString(), false));
                tblGen.AddCell(crearCelda("Incluye Instrucción:", true));
                tblGen.AddCell(crearCelda((poliza.INCLUYE_INSTRUCCION ?? "N").ToUpper() == "Y" ? "SÍ (Y)" : "NO (N)", false));

                PdfPCell cObsLbl = crearCelda("Observación:", true);
                PdfPCell cObsVal = crearCelda(string.IsNullOrWhiteSpace(poliza.OBSERVACION) ? "-" : poliza.OBSERVACION, false);
                cObsVal.Colspan = 3;
                tblGen.AddCell(cObsLbl);
                tblGen.AddCell(cObsVal);

                doc.Add(tblGen);

                // SECCIÓN 2: VIGENCIA DE COBERTURAS
                agregarTituloSeccion("2. VIGENCIA DE COBERTURAS (AÑO-MES-DÍA)");
                PdfPTable tblCob = new PdfPTable(3);
                tblCob.WidthPercentage = 100;
                tblCob.SetWidths(new float[] { 46f, 27f, 27f });

                tblCob.AddCell(crearCelda("Cobertura", true));
                tblCob.AddCell(crearCelda("Fecha Desde", true));
                tblCob.AddCell(crearCelda("Fecha Hasta", true));

                Action<string, string, string> addCob = (nombre, desde, hasta) =>
                {
                    tblCob.AddCell(crearCelda(nombre, false));
                    tblCob.AddCell(crearCelda(FormatearFechaPdf(desde), false));
                    tblCob.AddCell(crearCelda(FormatearFechaPdf(hasta), false));
                };

                addCob("Responsabilidad Civil", poliza.FECHA_DESDE_RESPONSABILIDAD_CIVIL, poliza.FECHA_HASTA_RESPONSABILIDAD_CIVL);
                addCob("Accidentes Personales", poliza.FECHA_DESDE_ACCIDENTE_PERSONAL, poliza.FECHA_HASTA_ACCIDENTE_PERSONAL);
                addCob("Pérdida de Licencia", poliza.FECHA_DESDE_PERDIDA_LICENCIA, poliza.FECHA_HASTA_PERDIDA_LICENCIA);
                addCob("Muerte Natural", poliza.FECHA_DESDE_MUERTE_NATURAL, poliza.FECHA_HASTA_MUERTE_NATURAL);
                addCob("Gastos Médicos (Tierra)", poliza.FECHA_DESDE_GASTOS_MEDICOS, poliza.FECHA_HASTA_GASTOS_MEDICOS);
                addCob("Caución", poliza.FECHA_DESDE_CAUCION, poliza.FECHA_HASTA_CAUCION);
                doc.Add(tblCob);

                // SECCIÓN 3: PILOTOS AUTORIZADOS
                agregarTituloSeccion("3. PILOTOS AUTORIZADOS EN LA PÓLIZA");
                PdfPTable tblPil = new PdfPTable(5);
                tblPil.WidthPercentage = 100;
                tblPil.SetWidths(new float[] { 7f, 43f, 12f, 22f, 16f });

                tblPil.AddCell(crearCelda("#", true));
                tblPil.AddCell(crearCelda("Nombres y Apellidos", true));
                tblPil.AddCell(crearCelda("Edad", true));
                tblPil.AddCell(crearCelda("Licencia", true));
                tblPil.AddCell(crearCelda("Horas Vuelo", true));

                if (poliza.ListaPilotos != null && poliza.ListaPilotos.Count > 0)
                {
                    int idx = 1;
                    foreach (tbPolizaSeguroPiloto pil in poliza.ListaPilotos)
                    {
                        tblPil.AddCell(crearCelda(idx.ToString(), false));
                        tblPil.AddCell(crearCelda(pil.NOMBRES_APELLIDOS, false));
                        tblPil.AddCell(crearCelda(pil.EDAD > 0 ? pil.EDAD.ToString() : "-", false));
                        tblPil.AddCell(crearCelda(pil.LICENCIA, false));
                        tblPil.AddCell(crearCelda(string.IsNullOrWhiteSpace(pil.HORAS_VUELO) ? "0" : pil.HORAS_VUELO, false));
                        idx++;
                    }
                }
                else
                {
                    PdfPCell cSinPil = crearCelda("No se registran pilotos asociados a esta póliza.", false);
                    cSinPil.Colspan = 5;
                    cSinPil.HorizontalAlignment = Element.ALIGN_CENTER;
                    tblPil.AddCell(cSinPil);
                }
                doc.Add(tblPil);

                // Pie de auditoría
                Paragraph pie = new Paragraph(
                    string.Format("\nRegistrado por: {0} ({1} {2})   |   Última modificación: {3} ({4} {5})",
                        string.IsNullOrWhiteSpace(poliza.USER_CR) ? "-" : poliza.USER_CR,
                        FormatearFechaPdf(poliza.DATE_CR),
                        poliza.HORA_CR ?? "",
                        string.IsNullOrWhiteSpace(poliza.USER_MD) ? "-" : poliza.USER_MD,
                        FormatearFechaPdf(poliza.DATE_MD),
                        poliza.HORA_MD ?? ""),
                    fSmall);
                pie.SpacingBefore = 12f;
                doc.Add(pie);

                doc.Close();
                return ms.ToArray();
            }
        }
    }
}