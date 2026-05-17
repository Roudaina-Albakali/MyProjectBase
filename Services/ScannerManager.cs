using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.IO.Ports;
#if WINDOWS
using System.Management;
#endif

namespace MyProjectBase.Services;

public partial class DeviceOrientationService
{
    private SerialPort? mySerialPort;
    private string? portDetected = null;
    public QueueBuffer SerialBuffer { get; } = new();
    
    public string OpenPort()
    {
        if (mySerialPort != null)
        {
            try
            {
                if (mySerialPort.IsOpen) mySerialPort.Close();
                mySerialPort.Dispose();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Erreur lors de la fermeture du port: {ex.Message}");
            }
            finally
            {
                mySerialPort = null;
            }
            return "Scanner déconnecté.";
        }
        else
        {
            if (OperatingSystem.IsWindows())
            {
#if WINDOWS
                try
                {
                    var searcher = new ManagementObjectSearcher(
                        "SELECT * FROM Win32_PnPEntity WHERE Name LIKE '%(COM%'");
                    foreach (ManagementObject queryObj in searcher.Get())
                    {
                        var id = queryObj["PNPDeviceID"]?.ToString() ?? "";
                        var nom = queryObj["Name"]?.ToString() ?? "";
                        if (id.Contains("PID_A4A7"))
                        {
                            var debut = nom.LastIndexOf("COM");
                            var fin = nom.LastIndexOf(")");
                            if (debut != -1 && fin != -1)
                            {
                                portDetected = nom.Substring(debut, fin - debut);
                                break;
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    return $"Erreur détection port : {ex.Message}";
                }
#else
                return "Détection WMI non disponible sur cette plateforme.";
#endif
            }
            else if (OperatingSystem.IsLinux())
            {
                string byId = "/dev/serial/by-id";
                if (Directory.Exists(byId))
                {
                    foreach (var device in Directory.GetFiles(byId))
                    {
                        if (device.Contains("A4A7", StringComparison.OrdinalIgnoreCase))
                        {
                            portDetected = Path.GetFullPath(device);
                            break;
                        }
                    }
                }
            }

            if (portDetected == null)
                return "Erreur : scanner non trouvé. Vérifiez la connexion.";

            mySerialPort = new SerialPort
            {
                BaudRate = 9600,
                PortName = portDetected,
                Parity = Parity.None,
                DataBits = 8,
                StopBits = StopBits.One,
                Handshake = Handshake.None,
                ReadTimeout = 10000,
                WriteTimeout = 10000
            };

            mySerialPort.DataReceived += new SerialDataReceivedEventHandler(DataHandler);

            try
            {
                mySerialPort.Open();
                return "Scanner connecté — scannez un code-barre";
            }
            catch (Exception ex)
            {
                return $"Erreur ouverture port: {ex.Message}";
            }
        }
    }
    public void ClosePort()
    {
        if (mySerialPort != null && mySerialPort.IsOpen)
        {
            try
            {
                mySerialPort.Close();
                mySerialPort.Dispose();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Erreur lors de la fermeture du port: {ex.Message}");
            }
            finally
            {
                mySerialPort = null;
            }
        }
    }
    private void DataHandler(object sender, EventArgs arg)
    {
        SerialPort sp = (SerialPort)sender;

        SerialBuffer.Enqueue(sp.ReadExisting());
    }
    
    public sealed partial class QueueBuffer : Queue
    {
        public event EventHandler? Changed;
        public override void Enqueue(object? obj)
        { 
            base.Enqueue(obj);
            Changed?.Invoke(this,EventArgs.Empty);
        }    
    }
}