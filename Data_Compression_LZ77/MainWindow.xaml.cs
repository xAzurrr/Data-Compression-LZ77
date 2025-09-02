using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;

namespace Data_Compression_LZ77
{
    public partial class MainWindow : Window
    {
        // Pfad zur geladenen Datei
        private string filePath;
        // Inhalt der geladenen Datei als Byte-Array
        private byte[] fileContent;
        // Komprimierte Daten als Liste von Tupeln (Offset, Länge, nächstes Byte)
        private List<(int offset, int length, byte nextByte)> compressedData;

        public MainWindow()
        {
            InitializeComponent(); // Initialisiert das Fenster und die Steuerelemente
        }

        // Wird aufgerufen, wenn der "Datei laden"-Button geklickt wird
        private void ButtonLoadFile_Click(object sender, RoutedEventArgs e)
        {
            // Dialog zum Auswählen einer Text- oder CSV-Datei
            OpenFileDialog fileDialog = new OpenFileDialog
            {
                Filter = "Text and CSV Files|*.txt;*.csv",
                // Startverzeichnis ist der Ordner, in dem die .exe liegt
                InitialDirectory = AppDomain.CurrentDomain.BaseDirectory
            };
            if (fileDialog.ShowDialog() == true)
            {
                filePath = fileDialog.FileName; // Dateipfad speichern
                fileContent = File.ReadAllBytes(filePath); // Datei als Bytes einlesen
                MessageBox.Show("File loaded: " + Path.GetFileName(filePath) + "\nSize: " + fileContent.Length + " bytes");
            }
        }

        // Wird aufgerufen, wenn der "Komprimieren"-Button geklickt wird
        private void ButtonCompressData_Click(object sender, RoutedEventArgs e)
        {
            // Prüfen, ob eine Datei geladen wurde
            if (fileContent == null)
            {
                MessageBox.Show("No file loaded");
                return;
            }

            // Komprimieren mit LZ77 (Fenstergröße 4096, Puffergröße 18)
            compressedData = CompressLZ77(fileContent, 4096, 18);

            // Dialog zum Speichern der komprimierten Datei
            SaveFileDialog saveDialog = new SaveFileDialog
            {
                Filter = "LZ77 Compressed|*.lz77",
                FileName = Path.GetFileNameWithoutExtension(filePath) + ".lz77"
            };
            if (saveDialog.ShowDialog() == true)
            {
                // Komprimierte Daten in Datei schreiben
                using (BinaryWriter writer = new BinaryWriter(File.Open(saveDialog.FileName, FileMode.Create)))
                {
                    foreach (var (offset, length, nextByte) in compressedData)
                    {
                        writer.Write((ushort)offset); // Offset als 2 Bytes
                        writer.Write((byte)length);   // Länge als 1 Byte
                        writer.Write(nextByte);       // Nächstes Byte
                    }
                }
                MessageBox.Show("Compressed file saved: " + saveDialog.FileName);
            }
        }

        // LZ77-Komprimierung: durchsucht das Fenster nach dem längsten Match
        private List<(int offset, int length, byte nextByte)> CompressLZ77(byte[] data, int windowSize, int bufferSize)
        {
            List<(int offset, int length, byte nextByte)> output = new List<(int offset, int length, byte nextByte)>();
            int position = 0;

            // Solange noch Daten übrig sind
            while (position < data.Length)
            {
                int bestLength = 0;    // Längstes gefundenes Match
                int bestDistance = 0;  // Abstand zum Match
                int searchStart = Math.Max(0, position - windowSize); // Anfang des Suchfensters

                // Suche im Fenster nach dem längsten Match
                for (int i = searchStart; i < position; i++)
                {
                    int length = 0;
                    // Vergleiche Bytes im Fenster und im Lookahead-Puffer
                    while (length < bufferSize &&
                           position + length < data.Length &&
                           data[i + length] == data[position + length])
                    {
                        length++;
                    }
                    // Wenn längeres Match gefunden, merken
                    if (length > bestLength)
                    {
                        bestLength = length;
                        bestDistance = position - i;
                    }
                }

                // Nächstes Byte nach dem Match (oder 0 am Ende)
                byte nextByte = position + bestLength < data.Length ? data[position + bestLength] : (byte)0;
                // Tupel (Offset, Länge, nächstes Byte) zur Ausgabe hinzufügen
                output.Add((bestDistance, bestLength, nextByte));
                // Position um Match-Länge + 1 weiter
                position += bestLength + 1;
            }

            return output;
        }
    }
}