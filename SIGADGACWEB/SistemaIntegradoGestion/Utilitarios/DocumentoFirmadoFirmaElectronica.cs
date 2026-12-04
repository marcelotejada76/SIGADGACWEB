using CapaModelo;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using iTextSharp.text.pdf;
using Org.BouncyCastle.Pkcs;
using iTextSharp.text.pdf.security;
using System.Configuration;
using Microsoft.Reporting.WebForms;
using SistemaIntegradoGestion.Utilitario;
using SistemaIntegradoGestion.Utilitarios;
using System.Text;
using iTextSharp.text;


using CapaDatos;
using ZXing;
using Newtonsoft.Json;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.X509;

namespace SistemaIntegradoGestion.Utilitarios
{
    public class DocumentoFirmadoFirmaElectronica
    {
        public static DocumentoFirmadoFirmaElectronica _instancia = null;
        private DocumentoFirmadoFirmaElectronica()
        {

        }

        public static DocumentoFirmadoFirmaElectronica Instancia
        {
            get
            {
                if (_instancia == null)
                {
                    _instancia = new DocumentoFirmadoFirmaElectronica();
                }
                return _instancia;
            }
        }


        public bool InsertaFirmaCertificadoPOADocumento(string inputPdfPath, string outputPdfPath, tbUsuario ousuario)
        {
            bool estado = false;
            string pathCertificado = string.Empty;
            string opiedeFirma = string.Empty;
            tbCertificadoDigital ocertificadoDigitalAto = new tbCertificadoDigital();
            tbUsuario oUsuarioAto = new tbUsuario();
            Pkcs12Store store = new Pkcs12Store();
            PdfSignatureAppearance appearance;
            string qrText = "Texto QR";
            string textoAdicional = "";


            try
            {
                var oCertificado = CD_CertificadoDigital.Instancia.CertificadoDigitalPorUsuario(ousuario.CodigoUsuario);
                store = storeCertificado(oCertificado, ousuario);

                string alias = null;
                foreach (string tAlias in store.Aliases)
                {
                    if (store.IsKeyEntry(tAlias))
                    {
                        alias = tAlias;
                        break;
                    }
                }

                // Generar la imagen QR
                BarcodeWriter writer = new BarcodeWriter { Format = BarcodeFormat.QR_CODE };
                var qrImage = writer.Write(qrText);

                using (var ms = new MemoryStream())
                {
                    AsymmetricKeyEntry keyEntry = store.GetKey(alias);
                    X509CertificateEntry[] chain = store.GetCertificateChain(alias);

                    qrImage.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                    var qrBytes = ms.ToArray();

                    var pk = store.GetKey(alias).Key;

                    using (FileStream fs = new FileStream(outputPdfPath, FileMode.Create, FileAccess.Write))
                    {

                        PdfReader reader = new PdfReader(inputPdfPath);
                        PdfStamper stamper = PdfStamper.CreateSignature(reader, fs, '\0');
                        appearance = stamper.SignatureAppearance;

                        // Configurar la apariencia de la firma
                        //appearance.Reason = "Firma digital";
                        //appearance.Location = "Ubicación";
                        //appearance.Contact = "Contacto";
                        appearance.CertificationLevel = PdfSignatureAppearance.CERTIFIED_NO_CHANGES_ALLOWED;

                        // Obtener el tamaño de la última página
                        Rectangle pageSize = reader.GetPageSize(reader.NumberOfPages);
                        float pageWidth = pageSize.Width;
                        float pageHeight = pageSize.Height;

                        // Posición del QR en la parte inferior izquierda
                        float qrWidth = 120; // Ancho del QR
                        float qrHeight = 120; // Altura del QR
                        float qrX = 100; // 20 unidades desde el borde izquierdo
                        float qrY = 50; // 20 unidades desde el borde inferior

                        // Agregar la imagen QR
                        PdfContentByte cb = stamper.GetOverContent(reader.NumberOfPages);
                        Image qrCodeImage = Image.GetInstance(qrBytes);
                        qrCodeImage.SetAbsolutePosition(qrX, qrY);
                        qrCodeImage.ScaleAbsolute(qrWidth, qrHeight);
                        cb.AddImage(qrCodeImage);

                        // Posición del texto en la parte inferior de la página
                        ColumnText.ShowTextAligned(cb, Element.ALIGN_LEFT, new Phrase(textoAdicional, new Font(Font.FontFamily.HELVETICA, 12)), 20, qrY + qrHeight + 10, 0);

                        // Posición de la firma visible
                        float sigWidth = 150; // Ancho de la firma
                        float sigHeight = 50; // Altura de la firma
                        float sigX = (pageWidth - sigWidth) / 2; // Centrado horizontalmente
                        float sigY = qrY + 60; // Debajo del QR y el texto

                        // Establecer la posición de la firma visible
                        appearance.SetVisibleSignature(new Rectangle(sigX, sigY, sigX + sigWidth, sigY + sigHeight), reader.NumberOfPages, null);
                        var codigoCertificado = chain.Select(c => c.Certificate).ToList();
                        // Crear el objeto de firma
                        IExternalSignature externalSignature = new PrivateKeySignature(keyEntry.Key, "SHA-256");
                        MakeSignature.SignDetached(appearance, externalSignature, chain.Select(c => c.Certificate).ToList(), null, null, null, 0, CryptoStandard.CMS);

                        stamper.Close();
                    }
                }



            }
            catch (Exception ex)
            {
                throw ex;
            }
            return estado;
        }

        public string InsertaFirmaDocumentoQR(string inputPdfPath, string outputPdfPath, tbCertificadoDigital ocertificadoDigital, tbUsuario ousuario)
        {
            string mensaje = string.Empty;
            tbSistema oSistema = new tbSistema();
            tbUsuario oUsuarioAto = new tbUsuario();
            Pkcs12Store store = new Pkcs12Store();
            PdfSignatureAppearance appearance;
            BarcodeQRCode barcodeQRCodeFirmaAera;
            Image codeQRImageFirmaAera;
            string alias = string.Empty;

            float x = 115; // Posición X de la esquina inferior izquierda
            float y = 130; // Posición Y de la esquina inferior izquierda
            string textoQRCodeFirma = string.Empty;
            string fechaFirma = string.Empty;

            try
            {
                oSistema = CD_Sistema.Instancia.GetFechaHoraSistema();
                fechaFirma = fechaDateAs400(oSistema.FechaSistema);
                var oCertificado = CD_CertificadoDigital.Instancia.CertificadoDigitalPorUsuario(ousuario.CodigoUsuario);

                if (ocertificadoDigital.PathDocumento.Length > 0)
                {
                    store = storeCertificado(oCertificado, ousuario);
                    if (store != null)
                    {
                        alias = store.Aliases.Cast<string>().FirstOrDefault(a => store.IsKeyEntry(a));
                        AsymmetricKeyEntry keyEntry = store.GetKey(alias);
                        X509CertificateEntry[] chain = store.GetCertificateChain(alias);



                    }
                    else
                    {
                        mensaje = "";
                    }
                }
                else
                {
                    mensaje = "La firma electrónica no está cargada en la base de datos";
                }
            }
            catch (Exception ex)
            {
                mensaje = ex.Message;
            }
            return mensaje;
        }


        public bool FirmarDocumentoPDFConQR(string inputPdfPath, string outputPdfPath, tbUsuario ousuario)
        {
            bool estado = false;
            string pathCertificado = string.Empty;
            string opiedeFirma = string.Empty;
            tbCertificadoDigital ocertificadoDigitalAto = new tbCertificadoDigital();
            tbUsuario oUsuarioAto = new tbUsuario();
            Pkcs12Store store = new Pkcs12Store();
            PdfSignatureAppearance appearance;
            string qrText = "Texto QR";
            string textoAdicional = "";


            try
            {
                var oCertificado = CD_CertificadoDigital.Instancia.CertificadoDigitalPorUsuario(ousuario.CodigoUsuario);
                store = storeCertificado(oCertificado, ousuario);

                string alias = null;
                foreach (string tAlias in store.Aliases)
                {
                    if (store.IsKeyEntry(tAlias))
                    {
                        alias = tAlias;
                        break;
                    }
                }

                // Generar la imagen QR
                BarcodeWriter writer = new BarcodeWriter { Format = BarcodeFormat.QR_CODE };
                var qrImage = writer.Write(qrText);

                using (var ms = new MemoryStream())
                {
                    qrImage.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                    var qrBytes = ms.ToArray();

                    AsymmetricKeyEntry keyEntry = store.GetKey(alias);
                    X509CertificateEntry[] chain = store.GetCertificateChain(alias);
                    var pk = store.GetKey(alias).Key;
                    PdfReader reader = new PdfReader(inputPdfPath);
                    using (FileStream fs = new FileStream(outputPdfPath, FileMode.Create, FileAccess.Write))
                    {
                        PdfStamper stamper = PdfStamper.CreateSignature(reader, fs, '\0');
                        appearance = stamper.SignatureAppearance;

                        // Configurar la apariencia de la firma
                        //appearance.Reason = "Firma digital";
                        //appearance.Location = "Ubicación";
                        //appearance.Contact = "Contacto";
                        appearance.CertificationLevel = PdfSignatureAppearance.CERTIFIED_NO_CHANGES_ALLOWED;

                        // Obtener el tamaño de la última página
                        Rectangle pageSize = reader.GetPageSize(reader.NumberOfPages);
                        float pageWidth = pageSize.Width;
                        float pageHeight = pageSize.Height;

                        // Posición del QR en la parte inferior izquierda
                        float qrWidth = 150; // Ancho del QR
                        float qrHeight = 150; // Altura del QR
                        float qrX = 385; // 20 unidades desde el borde izquierdo
                        float qrY = 10; // 20 unidades desde el borde inferior

                        // Agregar la imagen QR
                        PdfContentByte cb = stamper.GetOverContent(reader.NumberOfPages);
                        Image qrCodeImage = Image.GetInstance(qrBytes);
                        qrCodeImage.SetAbsolutePosition(qrX, qrY);
                        qrCodeImage.ScaleAbsolute(qrWidth, qrHeight);
                        cb.AddImage(qrCodeImage);

                        // Posición del texto en la parte inferior de la página
                        ColumnText.ShowTextAligned(cb, Element.ALIGN_JUSTIFIED_ALL, new Phrase(textoAdicional, new Font(Font.FontFamily.HELVETICA, 12)), 20, qrY + qrHeight + 10, 0);

                        // Posición de la firma visible
                        float sigWidth = 150; // Ancho de la firma
                        float sigHeight = 50; // Altura de la firma
                        float sigX = (pageWidth - sigWidth) / 2; // Centrado horizontalmente
                        float sigY = qrY + 60; // Debajo del QR y el texto
                                               //36, 748, 144, 780
                                               //appearance.SetVisibleSignature(new Rectangle(sigX, sigY, sigX + sigWidth, sigY + sigHeight), reader.NumberOfPages, "Signature");

                        // Establecer la posición de la firma visible
                        appearance.SetVisibleSignature(new Rectangle(sigX, sigY, sigX + sigWidth, sigY + sigHeight), reader.NumberOfPages, null);
                        var codigoCertificado = chain.Select(c => c.Certificate).ToList();
                        // Crear el objeto de firma
                        IExternalSignature externalSignature = new PrivateKeySignature(keyEntry.Key, "SHA-256");
                        MakeSignature.SignDetached(appearance, externalSignature, chain.Select(c => c.Certificate).ToList(), null, null, null, 0, CryptoStandard.CMS);

                        stamper.Close();
                        stamper.Dispose();

                    }


                    // Segunda firma
                    reader = new PdfReader(outputPdfPath); // Leer el documento con la primera firma

                    using (FileStream fs = new FileStream(outputPdfPath, FileMode.Create, FileAccess.Write))
                    {
                        PdfStamper stamper = PdfStamper.CreateSignature(reader, fs, '\0');
                        appearance = stamper.SignatureAppearance;

                        // Configurar la apariencia de la firma
                        //appearance.Reason = "Firma digital";
                        //appearance.Location = "Ubicación";
                        //appearance.Contact = "Contacto";
                        appearance.CertificationLevel = PdfSignatureAppearance.CERTIFIED_NO_CHANGES_ALLOWED;

                        // Obtener el tamaño de la última página
                        Rectangle pageSize = reader.GetPageSize(reader.NumberOfPages);
                        float pageWidth = pageSize.Width;
                        float pageHeight = pageSize.Height;

                        // Posición del QR en la parte inferior izquierda
                        float qrWidth = 150; // Ancho del QR
                        float qrHeight = 150; // Altura del QR
                        float qrX = 385; // 20 unidades desde el borde izquierdo
                        float qrY = 10; // 20 unidades desde el borde inferior

                        // Agregar la imagen QR
                        PdfContentByte cb = stamper.GetOverContent(reader.NumberOfPages);
                        Image qrCodeImage = Image.GetInstance(qrBytes);
                        qrCodeImage.SetAbsolutePosition(qrX, qrY);
                        qrCodeImage.ScaleAbsolute(qrWidth, qrHeight);
                        cb.AddImage(qrCodeImage);

                        // Posición del texto en la parte inferior de la página
                        ColumnText.ShowTextAligned(cb, Element.ALIGN_JUSTIFIED_ALL, new Phrase(textoAdicional, new Font(Font.FontFamily.HELVETICA, 12)), 20, qrY + qrHeight + 10, 0);

                        // Posición de la firma visible
                        float sigWidth = 150; // Ancho de la firma
                        float sigHeight = 50; // Altura de la firma
                        float sigX = (pageWidth - sigWidth) / 2; // Centrado horizontalmente
                        float sigY = qrY + 60; // Debajo del QR y el texto
                                               //36, 748, 144, 780
                                               //appearance.SetVisibleSignature(new Rectangle(sigX, sigY, sigX + sigWidth, sigY + sigHeight), reader.NumberOfPages, "Signature");
                        appearance.SetVisibleSignature(new Rectangle(36, 700, 144, 732), reader.NumberOfPages, "Signature");
                        // Establecer la posición de la firma visible
                        //appearance.SetVisibleSignature(new Rectangle(sigX, sigY, sigX + sigWidth, sigY + sigHeight), reader.NumberOfPages, null);
                        var codigoCertificado = chain.Select(c => c.Certificate).ToList();
                        // Crear el objeto de firma
                        IExternalSignature externalSignature = new PrivateKeySignature(keyEntry.Key, "SHA-256");
                        MakeSignature.SignDetached(appearance, externalSignature, chain.Select(c => c.Certificate).ToList(), null, null, null, 0, CryptoStandard.CMS);
                        stamper.Close();
                        stamper.Dispose();
                    }

                    reader.Close();

                }


            }
            catch (Exception ex)
            {
                throw ex;
            }
            return estado;
        }

        public bool PrimeraFirmarDocumentoPDFConQR(string inputPdfPath, string outputPdfPath, tbUsuario ousuario, string pathDirectorio)
        {
            bool estado = false;
            string pathCertificado = string.Empty;
            string opiedeFirma = string.Empty;
            tbCertificadoDigital ocertificadoDigitalAto = new tbCertificadoDigital();
            tbUsuario oUsuarioAto = new tbUsuario();
            Pkcs12Store store = new Pkcs12Store();
            PdfSignatureAppearance appearance;
            string qrText = "Texto QR";
            string textoAdicional = "";
            try
            {
                var oCertificado = CD_CertificadoDigital.Instancia.CertificadoDigitalPorUsuario(ousuario.CodigoUsuario);
                store = storeCertificado(oCertificado, ousuario);               
                string alias = null;
                foreach (string tAlias in store.Aliases)
                {
                    if (store.IsKeyEntry(tAlias))
                    {
                        alias = tAlias;
                        break;
                    }
                }

                // Generar la imagen QR
                BarcodeWriter writer = new BarcodeWriter { Format = BarcodeFormat.QR_CODE };
                using (var ms = new MemoryStream())
                {
                    AsymmetricKeyEntry keyEntry = store.GetKey(alias);
                    X509CertificateEntry[] chain = store.GetCertificateChain(alias);
                    string[] jsonString = chain[0].Certificate.SubjectDN.ToString().Split(',');
                    string nombreFirma = string.Empty;
                    for (int i = 0; i < jsonString.Length; i++)
                    {
                        if (jsonString[i].Contains("CN"))
                        {
                            nombreFirma = jsonString[i].ToString().Replace("CN=", "");
                        }
                    }
                    string textoFirmado = "FIRMADO: " + nombreFirma + "\n" + "FECHA: " + DateTime.Now.ToString("dd/MM/yyyy hh:mm:ss");
                    var qrImage = writer.Write(textoFirmado);

                    qrImage.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                    var qrBytes = ms.ToArray();

                    var pk = store.GetKey(alias).Key;
                    PdfReader reader = new PdfReader(inputPdfPath);
                    using (FileStream fs = new FileStream(outputPdfPath, FileMode.Create, FileAccess.Write))
                    {
                        PdfStamper stamper = PdfStamper.CreateSignature(reader, fs, '\0');
                        appearance = stamper.SignatureAppearance;
                        appearance.CertificationLevel = PdfSignatureAppearance.CERTIFIED_NO_CHANGES_ALLOWED;

                        // Obtener el tamaño de la última página
                        Rectangle pageSize = reader.GetPageSize(reader.NumberOfPages);
                        float pageWidth = pageSize.Width;
                        float pageHeight = pageSize.Height;

                        // Posición del QR en la parte inferior izquierda
                        float qrWidth = 100; // Ancho del QR
                        float qrHeight = 100; // Altura del QR
                        float qrX = 150; // 20 unidades desde el borde izquierdo
                        float qrY = 50; // 20 unidades desde el borde inferior

                        // Agregar la imagen QR
                        PdfContentByte cb = stamper.GetOverContent(reader.NumberOfPages);
                        Image qrCodeImage = Image.GetInstance(qrBytes);
                        qrCodeImage.SetAbsolutePosition(qrX, qrY);
                        qrCodeImage.ScaleAbsolute(qrWidth, qrHeight);
                        cb.AddImage(qrCodeImage);

                        // Posición del texto en la parte inferior de la página
                        ColumnText.ShowTextAligned(cb, Element.ALIGN_JUSTIFIED_ALL, new Phrase(textoAdicional, new Font(Font.FontFamily.HELVETICA, 12)), 20, qrY + qrHeight + 10, 0);

                        // Posición de la firma visible
                        float sigWidth = 150; // Ancho de la firma
                        float sigHeight = 50; // Altura de la firma
                        float sigX = (pageWidth - sigWidth) / 2; // Centrado horizontalmente
                        float sigY = qrY + 60; // Debajo del QR y el texto

                        appearance.SetVisibleSignature(new iTextSharp.text.Rectangle(390, 150, 240, 60), reader.NumberOfPages, null);
                        
                        // Crear el objeto de firma
                        IExternalSignature externalSignature = new PrivateKeySignature(keyEntry.Key, "SHA-256");
                        MakeSignature.SignDetached(appearance, externalSignature, chain.Select(c => c.Certificate).ToList(), null, null, null, 0, CryptoStandard.CMS);                       
                        stamper.Close();
                        stamper.Dispose();
                    }
                    reader.Close();
                    estado = true;
                }
            }
            catch (Exception ex)
            {
                throw ex;
            }
            return estado;
        }

        public bool SegundaFirmarDocumentoPDFConQR(string inputPdfPath, string outputPdfPath, tbUsuario ousuario, string pathDirectorio)
        {
            bool estado = false;
            string pathCertificado = string.Empty;
            string opiedeFirma = string.Empty;
            tbCertificadoDigital ocertificadoDigitalAto = new tbCertificadoDigital();
            tbUsuario oUsuarioAto = new tbUsuario();
            Pkcs12Store store = new Pkcs12Store();
            PdfSignatureAppearance appearance;
            string qrText = "Texto QR";
            try
            {
                var oCertificado = CD_CertificadoDigital.Instancia.CertificadoDigitalPorUsuario(ousuario.CodigoUsuario);
                store = storeCertificado(oCertificado, ousuario);
                string alias = null;
                foreach (string tAlias in store.Aliases)
                {
                    if (store.IsKeyEntry(tAlias))
                    {
                        alias = tAlias;
                        break;
                    }
                }
                // Generar la imagen QR
                BarcodeWriter writer = new BarcodeWriter { Format = BarcodeFormat.QR_CODE };
                using (var ms = new MemoryStream())
                {
                    AsymmetricKeyEntry keyEntry = store.GetKey(alias);
                    X509CertificateEntry[] chain = store.GetCertificateChain(alias);
                    string[] jsonString = chain[0].Certificate.SubjectDN.ToString().Split(',');
                    string nombreFirma = string.Empty;
                    for (int i = 0; i < jsonString.Length; i++)
                    {
                        if (jsonString[i].Contains("CN"))
                        {
                            nombreFirma = jsonString[i].ToString().Replace("CN=", "");
                        }
                    }


                    string textoFirmado = "FIRMADO: " + nombreFirma + "\n" + "FECHA: " + DateTime.Now.ToString("dd/MM/yyyy hh:mm:ss");
                    var qrImage = writer.Write(textoFirmado);

                    qrImage.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                    var qrBytes = ms.ToArray();


                    var pk = store.GetKey(alias).Key;
                    PdfReader reader = new PdfReader(inputPdfPath);
                    using (FileStream fs = new FileStream(outputPdfPath, FileMode.Create, FileAccess.Write))
                    {
                        PdfStamper stamper = PdfStamper.CreateSignature(reader, fs, '\0');
                        appearance = stamper.SignatureAppearance;

                        // Configurar la apariencia de la firma
                        //appearance.Reason = "Firma digital";
                        //appearance.Location = "Ubicación";
                        //appearance.Contact = "Contacto";
                        appearance.CertificationLevel = PdfSignatureAppearance.CERTIFIED_FORM_FILLING; // .CERTIFIED_NO_CHANGES_ALLOWED

                        // Obtener el tamaño de la última página
                        Rectangle pageSize = reader.GetPageSize(reader.NumberOfPages);
                        float pageWidth = pageSize.Width;
                        float pageHeight = pageSize.Height;

                        // Posición del QR en la parte inferior izquierda
                        float qrWidth = 100; // Ancho del QR
                        float qrHeight = 100; // Altura del QR
                        float qrX = 500; // 20 unidades desde el borde izquierdo
                        float qrY = 50; // 20 unidades desde el borde inferior

                        // Agregar la imagen QR
                        PdfContentByte cb = stamper.GetOverContent(reader.NumberOfPages);
                        Image qrCodeImage = Image.GetInstance(qrBytes);
                        qrCodeImage.SetAbsolutePosition(qrX, qrY);
                        qrCodeImage.ScaleAbsolute(qrWidth, qrHeight);
                        cb.AddImage(qrCodeImage);                        

                        appearance.SetVisibleSignature(new iTextSharp.text.Rectangle(690, 170, 590, 60), reader.NumberOfPages, null);
                        var codigoCertificado = chain.Select(c => c.Certificate).ToList();
                        // Crear el objeto de firma
                        IExternalSignature externalSignature = new PrivateKeySignature(keyEntry.Key, "SHA-256");
                        MakeSignature.SignDetached(appearance, externalSignature, chain.Select(c => c.Certificate).ToList(), null, null, null, 0, CryptoStandard.CMS);
                        // Agregar código QR
                        //AgregarCodigoQR(stamper, qrText);
                        stamper.Close();
                        stamper.Dispose();
                        estado = true;
                    }
                    reader.Close();
                }
            }
            catch (Exception ex)
            {
                throw ex;
            }
            return estado;
        }



        private List<string> LeerArchivo(string Path)
        {
            List<string> lineas = new List<string>();
            using (StreamReader sr = new StreamReader(Path))
            {
                sr.ReadLine();
                while (sr.Peek() != -1)
                {
                    lineas.Add(sr.ReadLine());
                }
            }
            return lineas;
        }

        private Pkcs12Store storeCertificado(tbCertificadoDigital ocertificado, tbUsuario ousuario)
        {
            string pathCertificado = string.Empty;
            string pathAutorizacion = string.Empty;
            tbCertificadoDigital ocertificadoDigital = new tbCertificadoDigital();
            tbUsuario oUsuarioAto = new tbUsuario();
            Pkcs12Store ostoreCertificado = null;
            try
            {
                //pathAutorizacion = Utilitario.Utilitarios.autorizacionURL;
                pathCertificado = Utilitarios.Utilitario.certificadoPOAUrl + @"\" + ousuario.CodigoUsuario;

                //if (!Directory.Exists(pathAutorizacion))
                //{
                //    Directory.CreateDirectory(pathAutorizacion);
                //}

                //var oCertificado = CD_CertificadoDigital.Instancia.CertificadoDigitalPorUsuario(ousuario.CodigoUsuario);

                string certificatePath = pathCertificado + @"\" + ocertificado.PathDocumento;
                string certificatePassword = SeguridadEncriptar.DesEncriptar(ocertificado.Contrasena);

                // Cargar el certificado
                Pkcs12Store store = new Pkcs12Store(new FileStream(certificatePath, FileMode.Open, FileAccess.Read), certificatePassword.ToCharArray());

                //objStore.Open(OpenFlags.ReadOnly);

                string alias = store.Aliases.Cast<string>().FirstOrDefault(a => store.IsKeyEntry(a));

                if (alias != null)
                {
                    ostoreCertificado = store;
                    // keyEntry = store.GetKey(alias);
                }
            }
            catch (Exception ex)
            {
                throw ex;
            }

            return ostoreCertificado;
        }


        private List<X509CertificateEntry> CertificadoAlias(string pathArchivo, string contrasena)
        {
            X509CertificateEntry[] chain = null;
            try
            {
                if (pathArchivo != null)
                {

                    // Cargar el certificado
                    Pkcs12Store store = new Pkcs12Store(new FileStream(pathArchivo, FileMode.Open, FileAccess.Read), contrasena.ToCharArray());
                    string alias = store.Aliases.Cast<string>().FirstOrDefault(a => store.IsKeyEntry(a));

                    AsymmetricKeyEntry keyEntry = store.GetKey(alias);
                    chain = store.GetCertificateChain(alias);
                    chain.Select(c => c.Certificate).ToList();

                }

            }
            catch (Exception ex)
            {
                chain = null;
            }
            return chain.ToList();
        }

        private iTextSharp.text.Image GetQRCode(string content)
        {
            iTextSharp.text.pdf.BarcodeQRCode qrcode = new iTextSharp.text.pdf.BarcodeQRCode(content, 150, 150, null);
            iTextSharp.text.Image img = qrcode.GetImage();
            //MemoryStream ms = new MemoryStream(img.OriginalData);
            return img; //System.Drawing.Image.FromStream(ms);
        }

        //
        private iTextSharp.text.Image GetQRCodeNew(string content)
        {
            iTextSharp.text.pdf.BarcodeQRCode qrcode = new iTextSharp.text.pdf.BarcodeQRCode(content, 100, 100, null);
            iTextSharp.text.Image img = qrcode.GetImage();
            //MemoryStream ms = new MemoryStream(img.OriginalData);
            return img; //System.Drawing.Image.FromStream(ms);
        }

        private String fechaDateAs400(string ofecha)
        {
            string odate = string.Empty;
            if (ofecha.Trim().Length > 0)
            {
                odate = ofecha.Substring(6, 2) + "/" + ofecha.Substring(4, 2) + "/" + ofecha.Substring(0, 4);
            }


            return odate;
        }


        private static void AgregarCodigoQR(PdfStamper stamper, string contenidoQR)
        {
            PdfContentByte over = stamper.GetOverContent(1); // Página 1 del PDF

            // Crear la imagen QR
            BarcodeQRCode qrcode = new BarcodeQRCode(contenidoQR, 100, 100, null);
            Image qrImage = qrcode.GetImage();
            qrImage.SetAbsolutePosition(450, 750); // Posición del código QR en el documento (modificar según necesidad)
            qrImage.ScaleAbsolute(100, 100); // Tamaño del código QR

            // Agregar la imagen QR al PDF
            over.AddImage(qrImage);
        }

        public bool PdfTieneFirmaElectronica(string rutaPdf)
        {
            if (string.IsNullOrWhiteSpace(rutaPdf) || !File.Exists(rutaPdf))
                return false;

            try
            {
                using (PdfReader reader = new PdfReader(rutaPdf))
                {
                    AcroFields fields = reader.AcroFields;
                    if (fields != null)
                    {
                        List<string> nombresFirmas = fields.GetSignatureNames();
                        return nombresFirmas != null && nombresFirmas.Count > 0;
                    }
                }
            }
            catch { }

            return false;
        }

        public ResultadoVerificacionCertificado VerificarCertificadoUsuario(tbUsuario ousuario)
        {
            ResultadoVerificacionCertificado resultado = new ResultadoVerificacionCertificado
            {
                TieneCertificadoValido = false,
                Mensaje = "No se pudo verificar el certificado digital del usuario."
            };

            if (ousuario == null || string.IsNullOrWhiteSpace(ousuario.CodigoUsuario))
            {
                resultado.Mensaje = "No se encontró el usuario en sesión.";
                return resultado;
            }

            try
            {
                tbCertificadoDigital oCertificado = CD_CertificadoDigital.Instancia.CertificadoDigitalPorUsuario(ousuario.CodigoUsuario.Trim());
                if (oCertificado == null || string.IsNullOrWhiteSpace(oCertificado.CodigoUsuario))
                {
                    resultado.Mensaje = "El usuario no tiene un certificado de firma electrónica registrado en el sistema. Puede seleccionar su archivo .p12 / .pfx para firmar.";
                    return resultado;
                }

                string asignado = (oCertificado.Asignado ?? string.Empty).Trim().ToUpper();
                if (asignado == "IA")
                {
                    resultado.Mensaje = "El certificado de firma electrónica registrado en el sistema está caducado. Puede seleccionar un archivo .p12 / .pfx vigente.";
                    return resultado;
                }

                if (asignado != "AC")
                {
                    resultado.Mensaje = "El certificado de firma electrónica registrado no se encuentra activo. Puede seleccionar su archivo .p12 / .pfx para firmar.";
                    return resultado;
                }

                // Validar fecha de vencimiento (formato AS400 yyyyMMdd)
                string fechaVencStr = (oCertificado.FechaVencimiento ?? string.Empty).Trim();
                DateTime fechaVencimiento;
                if (fechaVencStr.Length == 8 && DateTime.TryParseExact(fechaVencStr, "yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out fechaVencimiento))
                {
                    resultado.FechaVencimiento = fechaVencimiento.ToString("yyyy-MM-dd");
                    DateTime fechaReferencia = DateTime.Today;
                    try
                    {
                        tbSistema oSistema = CD_Sistema.Instancia.GetFechaHoraSistema();
                        DateTime fechaSis;
                        if (oSistema != null && !string.IsNullOrWhiteSpace(oSistema.FechaSistema)
                            && DateTime.TryParseExact(oSistema.FechaSistema.Trim(), "yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out fechaSis))
                        {
                            fechaReferencia = fechaSis;
                        }
                    }
                    catch { }

                    if (fechaVencimiento < fechaReferencia)
                    {
                        try
                        {
                            CD_CertificadoDigital.Instancia.CertificadoDigitalCambiaEstado("IA", ousuario.CodigoUsuario.Trim(), oCertificado.Secuencial);
                        }
                        catch { }
                        resultado.Mensaje = "El certificado de firma electrónica registrado caducó el " + resultado.FechaVencimiento + ". Puede seleccionar un archivo .p12 / .pfx vigente.";
                        return resultado;
                    }
                }

                string rutaResuelta = ResolverRutaCertificadoSistema(oCertificado, ousuario.CodigoUsuario.Trim());
                if (string.IsNullOrWhiteSpace(rutaResuelta) || !File.Exists(rutaResuelta))
                {
                    resultado.Mensaje = "No se encontró el archivo del certificado digital registrado en el servidor. Puede cargar su archivo .p12 / .pfx directamente.";
                    return resultado;
                }

                resultado.TieneCertificadoValido = true;
                resultado.NombreArchivoCertificado = Path.GetFileName(rutaResuelta);
                resultado.RutaCompleta = rutaResuelta;
                resultado.Mensaje = "Certificado digital activo y listo para firmar.";
                return resultado;
            }
            catch (Exception ex)
            {
                resultado.Mensaje = "No se pudo validar el certificado registrado (" + ex.Message + "). Puede cargar su archivo .p12 / .pfx directamente.";
                return resultado;
            }
        }

        private string ResolverRutaCertificadoSistema(tbCertificadoDigital oCertificado, string codigoUsuario)
        {
            if (oCertificado == null || string.IsNullOrWhiteSpace(oCertificado.PathDocumento))
                return string.Empty;

            string nombreDoc = oCertificado.PathDocumento.Trim();
            string[] candidatos = new string[]
            {
                Path.Combine(Utilitarios.Utilitario.certificadoPOAUrl, codigoUsuario, nombreDoc),
                Path.Combine(Utilitarios.Utilitario.certificadoURL, codigoUsuario, nombreDoc),
                nombreDoc
            };

            foreach (string ruta in candidatos)
            {
                try
                {
                    if (!string.IsNullOrWhiteSpace(ruta) && File.Exists(ruta))
                        return ruta;
                }
                catch { }
            }

            return candidatos[0];
        }

        public byte[] FirmarPolizaSeguroConCertificadoSistema(byte[] pdfSinFirma, tbUsuario ousuario, tbPolizaSeguro poliza, out string nombreFirmante, out string mensajeError)
        {
            nombreFirmante = string.Empty;
            mensajeError = string.Empty;

            ResultadoVerificacionCertificado verif = VerificarCertificadoUsuario(ousuario);
            if (!verif.TieneCertificadoValido)
            {
                mensajeError = verif.Mensaje;
                return null;
            }

            try
            {
                tbCertificadoDigital oCertificado = CD_CertificadoDigital.Instancia.CertificadoDigitalPorUsuario(ousuario.CodigoUsuario.Trim());
                string password = SeguridadEncriptar.DesEncriptar(oCertificado.Contrasena);
                using (FileStream fs = new FileStream(verif.RutaCompleta, FileMode.Open, FileAccess.Read))
                {
                    return FirmarPolizaSeguroConArchivoP12(pdfSinFirma, fs, password, ousuario, poliza, out nombreFirmante, out mensajeError);
                }
            }
            catch (Exception ex)
            {
                mensajeError = "Error al leer el certificado digital registrado: " + ex.Message;
                return null;
            }
        }

        public byte[] FirmarPolizaSeguroConArchivoP12(byte[] pdfSinFirma, Stream certificadoStream, string contrasena, tbUsuario ousuario, tbPolizaSeguro poliza, out string nombreFirmante, out string mensajeError)
        {
            nombreFirmante = string.Empty;
            mensajeError = string.Empty;

            if (pdfSinFirma == null || pdfSinFirma.Length == 0)
            {
                mensajeError = "No se generó el contenido PDF para firmar.";
                return null;
            }

            if (certificadoStream == null)
            {
                mensajeError = "Debe proporcionar un archivo de certificado digital (.p12 o .pfx).";
                return null;
            }

            if (string.IsNullOrEmpty(contrasena))
            {
                mensajeError = "Debe ingresar la contraseña del certificado digital.";
                return null;
            }

            try
            {
                Pkcs12Store store = new Pkcs12Store(certificadoStream, contrasena.ToCharArray());
                return AplicarFirmaElectronicaPolizaPdf(pdfSinFirma, store, ousuario, poliza, out nombreFirmante, out mensajeError);
            }
            catch (IOException)
            {
                mensajeError = "La contraseña del certificado digital es incorrecta o el archivo .p12 / .pfx no es válido.";
                return null;
            }
            catch (Exception ex)
            {
                mensajeError = "No se pudo abrir el certificado digital: " + ex.Message;
                return null;
            }
        }

        private byte[] AplicarFirmaElectronicaPolizaPdf(byte[] pdfSinFirma, Pkcs12Store store, tbUsuario ousuario, tbPolizaSeguro poliza, out string nombreFirmante, out string mensajeError)
        {
            nombreFirmante = string.Empty;
            mensajeError = string.Empty;

            string alias = store.Aliases.Cast<string>().FirstOrDefault(a => store.IsKeyEntry(a));
            if (string.IsNullOrEmpty(alias))
            {
                mensajeError = "El archivo de certificado no contiene una clave privada válida para firmar.";
                return null;
            }

            AsymmetricKeyEntry keyEntry = store.GetKey(alias);
            X509CertificateEntry[] chainEntries = store.GetCertificateChain(alias);
            if (keyEntry == null || chainEntries == null || chainEntries.Length == 0)
            {
                mensajeError = "No se pudo obtener la cadena de certificación del archivo seleccionado.";
                return null;
            }

            IList<Org.BouncyCastle.X509.X509Certificate> chain = chainEntries.Select(c => c.Certificate).ToList();
            Org.BouncyCastle.X509.X509Certificate certTitular = chain[0];

            DateTime ahoraUtc = DateTime.UtcNow;
            if (ahoraUtc > certTitular.NotAfter.ToUniversalTime())
            {
                mensajeError = "El certificado digital caducó el " + certTitular.NotAfter.ToLocalTime().ToString("yyyy-MM-dd") + ".";
                return null;
            }
            if (ahoraUtc < certTitular.NotBefore.ToUniversalTime())
            {
                mensajeError = "El certificado digital aún no se encuentra vigente (válido desde " + certTitular.NotBefore.ToLocalTime().ToString("yyyy-MM-dd") + ").";
                return null;
            }

            nombreFirmante = ExtraerNombreComunCertificado(certTitular, ousuario);

            string matriculaTxt = poliza != null && !string.IsNullOrWhiteSpace(poliza.CodigoPais_Matricula)
                ? poliza.CodigoPais_Matricula.Trim()
                : "-";
            string numCertTxt = poliza != null
                ? (poliza.NUMEROCERTIFICADO > 0 ? poliza.NUMEROCERTIFICADO.ToString() : (poliza.FECHA_REGISTRO ?? "-"))
                : "-";
            string correoContacto = poliza != null && !string.IsNullOrWhiteSpace(poliza.CORREO)
                ? poliza.CORREO.Trim()
                : (ousuario != null ? (ousuario.Correo ?? string.Empty).Trim() : string.Empty);
            string fechaFirmaStr = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

            string textoQR = string.Format(
                "FIRMADO ELECTRONICAMENTE POR: {0}\nENTIDAD: DGAC ECUADOR\nMATRICULA: {1}\nCERTIFICADO POLIZA: {2}\nFECHA: {3}",
                nombreFirmante, matriculaTxt, numCertTxt, fechaFirmaStr);

            using (MemoryStream outMs = new MemoryStream())
            using (PdfReader reader = new PdfReader(pdfSinFirma))
            {
                int ultimaPagina = reader.NumberOfPages;
                PdfStamper stamper = PdfStamper.CreateSignature(reader, outMs, '\0');

                // Dibujar recuadro limpio en el margen inferior reservado (y = 26..112)
                PdfContentByte cb = stamper.GetOverContent(ultimaPagina);
                cb.SaveState();
                cb.SetColorFill(new BaseColor(248, 250, 252));
                cb.SetColorStroke(new BaseColor(203, 213, 225));
                cb.SetLineWidth(0.75f);
                cb.Rectangle(36f, 26f, 523f, 86f);
                cb.FillStroke();
                cb.RestoreState();

                Font fTituloFirma = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 7.5f, new BaseColor(15, 76, 129));
                ColumnText.ShowTextAligned(cb, Element.ALIGN_LEFT,
                    new Phrase("VALIDACIÓN DE FIRMA ELECTRÓNICA", fTituloFirma),
                    44f, 102f, 0f);

                // Agregar código QR dentro del recuadro a la izquierda
                BarcodeQRCode qrcode = new BarcodeQRCode(textoQR, 120, 120, null);
                Image qrImage = qrcode.GetImage();
                qrImage.SetAbsolutePosition(44f, 32f);
                qrImage.ScaleAbsolute(66f, 66f);
                cb.AddImage(qrImage);

                // Configurar firma digital visible junto al QR
                PdfSignatureAppearance appearance = stamper.SignatureAppearance;
                appearance.CertificationLevel = PdfSignatureAppearance.CERTIFIED_NO_CHANGES_ALLOWED;
                appearance.Reason = "Emisión de Certificado de Póliza de Seguro - Matrícula " + matriculaTxt;
                appearance.Location = "Dirección General de Aviación Civil - Ecuador";
                if (!string.IsNullOrWhiteSpace(correoContacto))
                {
                    appearance.Contact = correoContacto;
                }
                appearance.Layer2Font = new Font(Font.FontFamily.HELVETICA, 7.5f, Font.NORMAL, new BaseColor(33, 37, 41));
                appearance.Layer2Text = string.Format(
                    "Firmado electrónicamente por:\n{0}\nRazón: Emisión de Póliza de Seguro (Matrícula: {1} | Cert. N° {2})\nUbicación: Dirección General de Aviación Civil - Ecuador\nFecha y hora: {3}",
                    nombreFirmante, matriculaTxt, numCertTxt, fechaFirmaStr);

                appearance.SetVisibleSignature(new Rectangle(120f, 32f, 550f, 98f), ultimaPagina, "FirmaElectronicaPoliza");

                IExternalSignature externalSignature = new PrivateKeySignature(keyEntry.Key, DigestAlgorithms.SHA256);
                MakeSignature.SignDetached(appearance, externalSignature, chain, null, null, null, 0, CryptoStandard.CMS);

                return outMs.ToArray();
            }
        }

        private string ExtraerNombreComunCertificado(Org.BouncyCastle.X509.X509Certificate cert, tbUsuario ousuario)
        {
            try
            {
                System.Collections.IList cnList = cert.SubjectDN.GetValueList(Org.BouncyCastle.Asn1.X509.X509Name.CN);
                if (cnList != null && cnList.Count > 0 && cnList[0] != null)
                {
                    string cn = cnList[0].ToString().Trim();
                    if (!string.IsNullOrWhiteSpace(cn))
                        return cn;
                }
            }
            catch { }

            if (ousuario != null && !string.IsNullOrWhiteSpace(ousuario.NombresUsuario))
                return ousuario.NombresUsuario.Trim();

            return ousuario != null && !string.IsNullOrWhiteSpace(ousuario.CodigoUsuario)
                ? ousuario.CodigoUsuario.Trim()
                : "FUNCIONARIO DGAC";
        }
    }

    public class ResultadoVerificacionCertificado
    {
        public bool TieneCertificadoValido { get; set; }
        public string Mensaje { get; set; }
        public string NombreArchivoCertificado { get; set; }
        public string FechaVencimiento { get; set; }
        public string RutaCompleta { get; set; }
    }
}