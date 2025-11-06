using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;

namespace PKE_Labor04
{
    public static class Trace
    {
        //logfajl eleresi utvonala
        private static readonly string logFilePath =
            @"C:\Users\Hunor\Documents\Egyetem masodik ev 2025-2026\GitHub\PKE_Labor\PKE_Labor04\event_log.txt";

        //Statikus konstruktor a logfajl inicializalasahoz
        static Trace()
        {
            try
            {
                string dir = Path.GetDirectoryName(logFilePath);
                if (!Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                if (File.Exists(logFilePath))
                    File.Delete(logFilePath);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Hiba a log inicializálásakor: " + ex.Message);
            }
        }

        // Nem blokkolo log írás
        public static async Task WriteAsync(string message)
        {
            try
            {
                string logEntry = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} - {message}{Environment.NewLine}";

                await Task.Run(() =>
                {
                    File.AppendAllText(logFilePath, logEntry);
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine("Hiba a logolás során: " + ex.Message);
            }
        }
    }
}

