using System;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.IO;
using System.IO.Ports;
using System.Text.RegularExpressions;


namespace NewControllerProgrammer
{
    public partial class Form1 : Form
    {
        // Setting up varables to be used
        private SerialPort comPort;
        private string[] lines;
        private int currentLineIndex;
        string portName;
        Array portsList;
        int baudRate;
        int dataBits;
        int PauseTime;
        private ComboBox comboBox1;
        int comPortTest=0;
        string selectedFilePath1;
        string fileAndPath = "";
        SaveFileDialog saveFileDialog1 = new SaveFileDialog();
        OpenFileDialog openFileDialog1 = new OpenFileDialog();
        public Form1()
        {
            // Open the page for data entry
            InitializeComponent();
            InitializeGroupBox();
        }

        // Comport Settings
        private void InitializeGroupBox()
        {

            int[] pauseTimeOptions = { 6000, 5000, 4000, 3000, 2000, 1000, 500 };
            pauseTime.DataSource = pauseTimeOptions;
            string[] ports = SerialPort.GetPortNames();
            if (ports.Length == 0)
            {
                MessageBox.Show("No COM ports are available.");
                // stop and reset

            }
            else
            {
                // Populate the ComboBox with available COM ports
                comPortComboBox.Items.AddRange(ports);
                comPortComboBox.SelectedIndex = 0;

                // Define common baud rates
                int[] baudRateOptions = { 9600, 1200, 2400, 4800, 19200, 38400, 57600, 115200 };

                // Populate the ComboBox with baud rates
                baudRateComboBox.DataSource = baudRateOptions;
                
                // Set Data bits, normally 8
                int[] dataBitOptions = { 8,7 };
                dataBitsComboBox.DataSource = dataBitOptions;
                
                // parity always None
                string[] parityOptions = { "None" };
                parityComboBox.DataSource = parityOptions;

                // Stop bit always 1
                string[] stopBitOptions = { "One" };
                stopBitsComboBox.DataSource = stopBitOptions;
            }
            saveFileDialog1.FileName = "c:\\ControllerFiles\\Archives\\Archive.txt";
        }
        private void SelectionGroup(object sender, EventArgs e)
        {   // Called by "Reset Comport" button

            portName = comPortComboBox.SelectedItem.ToString();
            comPort = new SerialPort(portName);
            baudRate = (int)baudRateComboBox.SelectedItem;
            //comPort.PortName = portName;
            comPort.BaudRate = baudRate;
            dataBits = (int)dataBitsComboBox.SelectedItem;
            comPort.DataBits = dataBits;
            comPort.Handshake = System.IO.Ports.Handshake.None;
            comPort.Parity = System.IO.Ports.Parity.None;
            comPort.StopBits = System.IO.Ports.StopBits.One;
            comPort.Open();
            comPortTest = 1;
            comPort.Close();
        }
        private async void btnSendToComPort_Click(object sender, EventArgs e)
        {

            // test if comport has been set
            if (comPortTest == 1)
            {

                if (!comPort.IsOpen)
                {
                    try
                    {
                        // Open the COM port
                        comPort.PortName = portName;// Change to your COM port
                        comPort.Open();
                        // Send lines to the COM port
                        await SendLinesToComPort();

                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Error opening COM port: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                    finally
                    {
                        // Close the COM port
                        comPort.Close();
                    }
                }
            }
            else { InitializeGroupBox(); }
        }


        // File entry
        private void btnOpenFile_Click(object sender, EventArgs e)
        {
            const string initialDirectory = "c:\\ControllerFiles";
            
            //SelectFile(V,fileAndPath);
            openFileDialog1.InitialDirectory = initialDirectory;
            openFileDialog1.Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*";
            DialogResult result = openFileDialog1.ShowDialog();
            if (result == DialogResult.OK && !string.IsNullOrWhiteSpace(openFileDialog1.FileName))
            {   
                fileAndPath = openFileDialog1.FileName;
            }
            openFileDialog1.InitialDirectory = fileAndPath;
            if (fileAndPath != null)
            {
                try
                {
                   
                    lines = File.ReadAllLines(fileAndPath);
                    currentLineIndex = 0;
                    txtLog.AppendText($"File loaded: {fileAndPath}{Environment.NewLine}");
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error reading file: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            else
            {
                MessageBox.Show("No file selected.");
                // stop and reset
            }

        }
        
        private async Task SendLinesToComPort()
        {
            comPort.WriteLine("\r");
            while (currentLineIndex < lines.Length)
            {
                // Strip comments by removing text after ;
                string cleanedLine = lines[currentLineIndex].Split(';')[0].Trim();
                string strippedString = RemoveNonAsciiCharacters(cleanedLine);
                // Send the cleaned line to the COM port
                if (strippedString != "")
                {
                    //path to the archive file
                    
                    string path = saveFileDialog1.FileName;
                    File.AppendAllText(saveFileDialog1.FileName, strippedString + Environment.NewLine);
                    comPort.WriteLine($"{strippedString}" + '\r');
                    txtLog.AppendText(strippedString + Environment.NewLine);

                    ReceiveData();
                    PauseTime = (int)pauseTime.SelectedItem;
                    await Task.Delay(PauseTime);
                }
                currentLineIndex++;
            }
            // Process the received data as needed
            txtLog.AppendText("All lines sent successfully.{Environment.NewLine}");
        }
        private void btnStop_Click(object sender, EventArgs e)
        {
            // Stop sending lines
            currentLineIndex = lines.Length;
            txtLog.AppendText("Sending stopped by user.{Environment.NewLine}");
        }

        private void btnClearLog_Click(object sender, EventArgs e)
        {
            // Clear log
            txtLog.Clear();
        }
        static string RemoveNonAsciiCharacters(string input)
        {
            int L = 0; // local, not the class field — reset every call
            // Using regular expression to match numeric,white space or enter characters
            string pattern = @"[^\s\r\x23\x2A\x30-\x39]";
            MatchCollection matches = Regex.Matches(input, pattern);

            // Remove non-ASCII characters from the input string
            string strippedString = Regex.Replace(input, pattern, string.Empty);

            return strippedString;
        }

        private void ReceiveData()
        {
            // Read the incoming data asynchronously
            // Process the received data as needed
            if (!comPort.IsOpen)
            {
                tbData.AppendText(Environment.NewLine);
                return;
            }
            
            int bytes = comPort.BytesToRead;
            byte[] buffer = new byte[bytes];
            comPort.Read(buffer, 0, bytes);
            var str = System.Text.Encoding.Default.GetString(buffer);
            
            tbData.AppendText(str);
            
            string[] lines = str.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            //Loop through the lines and check if "DTFM" for line count

            foreach (string line in lines)
            {
                
                if (line.StartsWith("DTMF"))
                {
                    L++;
                
                }
            }

            // Loop through the lines and check if "OK" is on two continuous lines
            for (int i = 0; i < lines.Length - 1; i++)
            {
                if (lines[i].Trim() == "OK" && lines[i + 1].Trim() == "OK")
                {
                    return;
                }
            }
            
            if (L > 1)
            {
                MessageBox.Show($"Error in Line {L}");
            }
            

        }
        private void button1_Click(object sender, System.EventArgs e)
        {
            saveFileDialog1.Filter = "Archive | *.txt";
            
            saveFileDialog1.Title = "Save Archive File";
            saveFileDialog1.RestoreDirectory = true;
            const string V = "c:\\ControllerFiles";
            saveFileDialog1.InitialDirectory = V;

            if (!Directory.Exists(saveFileDialog1.InitialDirectory))
            {
                Directory.CreateDirectory(V);
            };

            // create subdir 
            const string v = "c:\\ControllerFiles\\Archives";
            saveFileDialog1.InitialDirectory = v;
            if (!Directory.Exists(saveFileDialog1.InitialDirectory))
            {
                Directory.CreateDirectory(v);
            };
            string selectedFilePath1 = saveFileDialog1.InitialDirectory;
            if (selectedFilePath1 != null)
            {
                try
                {
                    if (saveFileDialog1.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                    {
                        File.WriteAllText(saveFileDialog1.FileName, "");
                    }

                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error reading file: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            else
            {
                Console.WriteLine("No file selected.");
                // stop and reset to beginning
            }
            SaveFileDialog saveFileDialog = new SaveFileDialog();
        }

        private void SelectionGroup(object sender, MouseEventArgs e)
        {

        }

        private void groupBox2_Enter(object sender, EventArgs e)
        {

        }

        
        
    }
}

