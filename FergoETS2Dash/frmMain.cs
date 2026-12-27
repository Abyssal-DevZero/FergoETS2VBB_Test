using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Net.NetworkInformation;
using Fleck;
using Ets.Telemetry.Server.Data;
using Ets.Telemetry.Server.Input;
using System.Reflection;

namespace FergoETS2Dash {
	//Everything in this class runs on the UI thread. The events of the servers come from other threads, RunOnUI passes
	//them on, so nothing has to be locked.
	public partial class frmMain : Form {
		const string ConfigPath = "config.cfg";
		const int MaxLogLines = 500;

		//The timer ticks ten times per second
		const int TicksPerPing = 20;

		//Devices send a sign of life every second
		static readonly TimeSpan ReleaseTimeout = TimeSpan.FromSeconds(4);
		static readonly TimeSpan DisconnectTimeout = TimeSpan.FromSeconds(15);

		WebSocketServer serverWS = null;
		SimpleHTTPServer serverHTTP = null;

		readonly List<Client> clients = new List<Client>();
		readonly Ets2TelemetryDataReader etsData = Ets2TelemetryDataReader.Instance;
		readonly Ets2GameInputs gameInputs = new Ets2GameInputs();
		readonly ButtonPresser presser;
		readonly ArrivalEstimate arrival = new ArrivalEstimate();
		Configuration config = new Configuration();

		bool isMapping = false;
		bool isConnected = false;

		//What the devices already know
		readonly Dictionary<string, string> sentValues = new Dictionary<string, string>();
		int ticksUntilPing = 0;

		public frmMain() {
			InitializeComponent();

			presser = new ButtonPresser(gameInputs);

			colAcao.Items.AddRange(GameAction.All.Select(a => a.Description).ToArray());
		}

		private void cmbStartServer_Click(object sender, EventArgs e) {

			if (!isConnected) {
				if (int.TryParse(txtPort.Text, out int port)) {
					Log("Validating network configuration...");

					//Check if the firewall and http rules are ok
					bool isConfigured = Setup.Check(port, "Fergo ETS2 Virtual Button Box");

					//If not, exit
					if (!isConfigured) {
						Application.Exit();
						return;
					}

					//Start HTTP server and WebSocket
					StartHTTP(@"web\", "*", port);
					StartSocket(string.Format("ws://0.0.0.0:{0}", port + 1));

					//If both are connected, validate everything
					CheckAllConected();
				} else {
					MessageBox.Show("Invalid port number");
				}
			} else {
				//Stop all sockets
				StopHTTP();
				StopSocket();

				//Validade connections
				CheckAllConected();
			}
			
		}

		//Start the websocket and manages all client connections
		private void StartSocket(string Address) {
			serverWS = new WebSocketServer(Address);
			serverWS.Start(socket => {
				socket.OnOpen = () => {
					if (IsAllowedOrigin(socket.ConnectionInfo)) {
						RunOnUI(() => FindOrAddClient(socket));
					} else {
						Log("<- Refused connection from another website: " + socket.ConnectionInfo.Origin);
						socket.Close();
					}
				};
				socket.OnClose = () => RunOnUI(() => RemoveClient(socket));
				//The first message may arrive before the open event, so it can't rely on what happens there
				socket.OnMessage = message => {
					if (IsAllowedOrigin(socket.ConnectionInfo))
						RunOnUI(() => ProcessMessage(socket, message));
				};
			});

			Log("WebSocket server started");
		}

		//Returns null if the connection is already closed
		private Client FindOrAddClient(IWebSocketConnection socket) {
			Client client = clients.Find(c => c.IsSameConnection(socket));

			if (client == null && socket.IsAvailable) {
				client = new Client(socket);
				clients.Add(client);
				Log("<- New connection from: " + client.Address);
			}

			return client;
		}

		private void RemoveClient(IWebSocketConnection socket) {
			Client client = clients.Find(c => c.IsSameConnection(socket));
			if (client != null) {
				clients.Remove(client);
				ReleaseButtons(client);
				Log("<- Connection closed from: " + client.Address);
			}
		}

		//A device that is gone can't release its buttons anymore
		private void ReleaseButtons(Client client) {
			foreach (string name in client.HeldButtons)
				presser.Release(name);
			client.HeldButtons.Clear();
		}

		//Browsers always send which page opened the connection. Only the page served by this application (same address,
		//WebSocket port - 1) is accepted, otherwise any website could press the mapped keys. Clients that are not
		//browsers don't send an origin.
		private static bool IsAllowedOrigin(IWebSocketConnectionInfo info) {
			if (string.IsNullOrEmpty(info.Origin))
				return true;

			return Uri.TryCreate(info.Origin, UriKind.Absolute, out Uri origin) &&
				Uri.TryCreate("http://" + info.Host, UriKind.Absolute, out Uri server) &&
				origin.Host.Equals(server.Host, StringComparison.OrdinalIgnoreCase) &&
				origin.Port == server.Port - 1;
		}

		//Disconect all websocket clients and terminates the connection
		private void StopSocket() {
			clients.ForEach(c => c.Close());
			clients.Clear();
			presser.ReleaseAll();

			if (serverWS != null) {
				serverWS.Dispose();
				serverWS = null;

				Log("WebSocket server stopped");
			}

		}

		//Start HTTP listener that servers the webapp
		private void StartHTTP(string Path, string IP, int Port) {
			serverHTTP = new SimpleHTTPServer(Path, IP, Port);

			Log("HTTP server started");
		}

		//Stop HTTP server
		private void StopHTTP() {
			if (serverHTTP != null) {
				serverHTTP.Stop();
				serverHTTP = null;

				Log("HTTP server stopped");
			}
		}

		//Get the active ethernet interface IP address
		private string GetInternalIP() {
			foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces()) {
				if (ni.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 || ni.NetworkInterfaceType == NetworkInterfaceType.Ethernet) {
					foreach (UnicastIPAddressInformation ip in ni.GetIPProperties().UnicastAddresses) {
						if (ip.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork) {
							return ip.Address.ToString();
						}
					}
				}
			}

			return null;
		}

		//Check if all the conections are active and configures buttons, logs, etc...
		private void CheckAllConected() {
			if (serverHTTP != null && serverWS != null) {
				string IP = GetInternalIP();

				if (IP != null)
					Log("Servers are running! Go to 'http://" + IP + ":" + serverHTTP.Port + "' to access Fergo ETS2 VBB");
				else
					Log("Servers are running, but I was unable to resolve your internal IP address");

				cmbStartServer.Enabled = true;
				cmbStartServer.Text = "Stop server";

				cmbMapear.Enabled = true;

				tmrUpdate.Enabled = true;

				lblServidor.Text = "Server connected";
				lblServidor.ForeColor = Color.DarkGreen;

				isConnected = true;
			} else if (serverHTTP == null && serverWS == null) {
				Log("All servers stopped");

				cmbStartServer.Enabled = true;
				cmbStartServer.Text = "Start server";

				cmbMapear.Enabled = false;
				
				tmrUpdate.Enabled = false;

				lblServidor.Text = "Server disconnected";
				lblServidor.ForeColor = Color.DarkRed;

				isConnected = false;
			}
		}

		//Runs an action on the UI thread, where it waits for its turn
		private void RunOnUI(Action action) {
			try {
				if (IsHandleCreated && !IsDisposed)
					BeginInvoke(action);
			} catch (InvalidOperationException) {
				//The window was closed just now
			}
		}

		//Logs messages to the listbox
		private void Log(string Message) {
			string line = string.Format("[{0:HH:mm:ss}] {1}", DateTime.Now, Message);

			RunOnUI(() => {
				if (lstLog.Items.Count >= MaxLogLines)
					lstLog.Items.RemoveAt(0);
				lstLog.Items.Add(line);
				lstLog.TopIndex = lstLog.Items.Count - 1;
			});
		}

		//Sends the values that changed to the devices, and all of them to new devices
		private void SendValues(Dictionary<string, string> values) {
			Dictionary<string, string> changes = values
				.Where(v => !sentValues.TryGetValue(v.Key, out string sent) || sent != v.Value)
				.ToDictionary(v => v.Key, v => v.Value);

			foreach (KeyValuePair<string, string> change in changes)
				sentValues[change.Key] = change.Value;

			//Shows the devices that the connection still works, even if nothing changes
			if (--ticksUntilPing <= 0) {
				ticksUntilPing = TicksPerPing;
				changes["ping"] = "1";
			}

			string message = changes.Count > 0 ? ClientMessage.Create(changes) : null;

			foreach (Client client in clients) {
				if (client.NeedsAllValues) {
					client.NeedsAllValues = false;
					client.Send(ClientMessage.Create(sentValues));
				} else if (message != null) {
					client.Send(message);
				}
			}
		}

		//Process the incoming messages from the websocket clients
		private void ProcessMessage(IWebSocketConnection socket, string Message) {
			Client client = FindOrAddClient(socket);
			string[] split = Message.Split('@');

			//Only properly formatted messages (variable@value)
			if (client == null || split.Length != 2)
				return;

			string name = split[0];

			if (name == "ping") {
				client.ShowSignOfLife();
			} else if (split[1] == "down") {
				if (isMapping)
					AddMapping(name);
				else if (client.HeldButtons.Add(name))
					PressButton(name);
			} else if (split[1] == "up") {
				if (client.HeldButtons.Remove(name))
					presser.Release(name);
			}
		}

		private void PressButton(string name) {
			EventMapping mapping = config.Find(name);

			if (mapping == null) {
				Log("Pressed " + name + ", which is not mapped");
			} else {
				string pressed = presser.Press(mapping, config.UseGameInputs);
				if (pressed != null)
					Log("Pressed " + name + " -> " + pressed);
			}
		}

		//If the user is mapping a new command, add to the mappings list
		private void AddMapping(string name) {
			//These characters separate the values in the configuration file
			bool isValid = name != "" && name.IndexOfAny(new[] { '|', '\r', '\n' }) < 0;

			if (isValid && config.Find(name) == null) {
				config.Add(name);
				UpdateList();
			}
		}

		//Refreshes the DataGridView with the current key mappings
		private void UpdateList() {
			dgvComandos.Rows.Clear();
			foreach (EventMapping mapeamento in config.Mappings)
				dgvComandos.Rows.Add(new object[] { mapeamento.Nome, mapeamento.FriendlyKey, GameAction.FindDescription(mapeamento.Action) });
		}

		//When exiting the application...
		private void frmMain_FormClosing(object sender, FormClosingEventArgs e) {
			//Closes all the connections
			StopHTTP();
			StopSocket();
			gameInputs.Dispose();

			//Saves the current settings to disk
			config.Port = txtPort.Text;
			config.Save(ConfigPath);
		}

		//Telemetry update
		private void tmrUpdate_Tick(object sender, EventArgs e) {
			gameInputs.Beat();
			CheckClients();

			IEts2TelemetryData data = etsData.IsConnected ? etsData.Read() : null;
			if (data != null && !data.Game.Connected)
				data = null;

			ShowStatus(lblETS, data != null, "ETS2 detected", "ETS2 not detected");
			ShowInputStatus(data != null);

			arrival.Update(data != null, data != null && data.Game.Paused, data != null ? data.Navigation.EstimatedDistance / 1000.0 : 0);

			SendValues(TelemetryValues.Create(data, arrival.SecondsLeft));
		}

		//A device that goes to sleep or loses the network doesn't always close its connection
		private void CheckClients() {
			foreach (Client client in clients.ToList()) {
				if (client.SilentTime > ReleaseTimeout)
					ReleaseButtons(client);

				if (client.SilentTime > DisconnectTimeout) {
					clients.Remove(client);
					client.Close();
					Log("<- Connection lost to: " + client.Address);
				}
			}
		}

		private void ShowInputStatus(bool isGameRunning) {
			if (!config.UseGameInputs)
				ShowStatus(lblInputs, false, "", "Keys only");
			else
				ShowStatus(lblInputs, isGameRunning && gameInputs.IsAvailable, "Keys and game actions",
					isGameRunning ? "Keys only (old plugin)" : "No game for actions");
		}

		private static void ShowStatus(Label label, bool isGood, string goodText, string badText) {
			Color color = isGood ? Color.DarkGreen : Color.DarkRed;
			string text = isGood ? goodText : badText;

			if (label.Text != text)
				label.Text = text;
			if (label.ForeColor != color)
				label.ForeColor = color;
		}

		private void chkGameInputs_CheckedChanged(object sender, EventArgs e) {
			presser.ReleaseAll();
			config.UseGameInputs = chkGameInputs.Checked;
		}

		//When user clicks on the map button, 
		private void cmbMapear_Click(object sender, EventArgs e) {
			if (!isMapping) {
				MessageBox.Show("Press a virtual button on your device in order to add it do the list. You can then assign a virtual keypress to it.",
								"Command mapping", MessageBoxButtons.OK, MessageBoxIcon.Information);

				presser.ReleaseAll();
				isMapping = true;
				cmbMapear.Text = "End mapping";
				dgvComandos.Columns[1].DefaultCellStyle.BackColor = Color.LightGreen;
			} else {
				isMapping = false;
				cmbMapear.Text = "Map commands";
				dgvComandos.Columns[1].DefaultCellStyle.BackColor = Color.White;
			}

		}

		private void frmMain_Load(object sender, EventArgs e) {
			lblETS.ForeColor = Color.DarkRed;
			lblServidor.ForeColor = Color.DarkRed;
			lblInputs.ForeColor = Color.DarkRed;

			config = Configuration.Load(ConfigPath);
			txtPort.Text = config.Port;
			chkGameInputs.Checked = config.UseGameInputs;

			UpdateList();

			this.Activate();

			this.Text += " v" + Assembly.GetExecutingAssembly().GetName().Version;
		}

		//Applies a selected action immediately, not only when the user leaves the cell
		private void dgvComandos_CurrentCellDirtyStateChanged(object sender, EventArgs e) {
			if (dgvComandos.IsCurrentCellDirty)
				dgvComandos.CommitEdit(DataGridViewDataErrorContexts.Commit);
		}

		private void dgvComandos_CellValueChanged(object sender, DataGridViewCellEventArgs e) {
			if (e.RowIndex < 0 || e.ColumnIndex != colAcao.Index)
				return;

			DataGridViewRow row = dgvComandos.Rows[e.RowIndex];
			EventMapping mapping = config.Find((string)row.Cells[colComando.Index].Value);
			if (mapping != null)
				mapping.Action = GameAction.FindName((string)row.Cells[colAcao.Index].Value);
		}

		//The grid uses some keys (such as TAB) to move the focus, so they would never reach the KeyDown event below
		private void dgvComandos_PreviewKeyDown(object sender, PreviewKeyDownEventArgs e) {
			if (isMapping && dgvComandos.CurrentCell != null && dgvComandos.CurrentCell.ColumnIndex == 1)
				e.IsInputKey = true;
		}

		private void dgvComandos_KeyDown(object sender, KeyEventArgs e) {
			//If the user is in mapping mode and clicks the 'Key' column, assign the key to the command
			if (isMapping) {
				if (dgvComandos.CurrentCell != null && dgvComandos.CurrentCell.ColumnIndex == 1) {
					string mapName = dgvComandos.CurrentRow.Cells[0].Value.ToString();
					EventMapping existing = config.Find(mapName);
					if (existing != null) {
						existing.SetKey(e.KeyCode);

						dgvComandos.CurrentRow.Cells[1].Value = existing.FriendlyKey;

						//Keeps the grid from also using the key to move to another cell
						e.Handled = true;
					}

				}
			//If the user is not in edit mode, manages the removal of command mappings
			} else {
				if (dgvComandos.CurrentRow != null) {
					if (e.KeyCode == Keys.Delete) {
						string mapName = dgvComandos.CurrentRow.Cells[0].Value.ToString();
						if (MessageBox.Show($"Do you really want to delete '{mapName}'?", "Remove mapping", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes) {
							config.Mappings.RemoveAll(d => d.Nome == mapName);

							UpdateList();
						}
						
					}
				}
			}
		}

	}

	
}
