var DEBUG = false;

//The server sends a sign of life every 2 seconds, and expects one every 4 seconds
var PING_INTERVAL = 1000;
var CONNECTION_TIMEOUT = 6000;
var RECONNECT_DELAY = 1000;

var socket = null;
var socketConnected = 0;
var lastMessageTime = 0;
var serverSendsPings = false;

var telemetryVars = new Array(28);
var currentPage = 0;
var pages = [];

var buttons = document.getElementsByClassName("grid_botao");

$.ajax({
  url: "template.json",
  async: false,
  cache: false,
  dataType: 'json',
  success: function (response) {
    pages = response;
  }
});

//The job page follows the pages of the template. It has room for the buttons of the last row only.
function AddJobPage() {
    var page = { isJobPage: true, button: [] };
    for (var i = 0; i < buttons.length; i++)
        page.button.push({ id: "", name: "", icon: "", telemetry: -1, colorOn: "#111111", colorOff: "#111111" });

    page.button[14] = { id: "prev_page", name: "Previous Page", icon: "&#x25c4;", telemetry: -1, colorOn: "#FFFFFF", colorOff: "#c0c0c0" };
    pages.push(page);
}

function ShowPage(page) {
    if (pages[page] != null) {
        for (var i = 0; i < buttons.length; i ++ ) {
            var button = pages[page].button[i];

            buttons[i].children[0].children[0].innerHTML = button.icon;
            buttons[i].children[0].children[1].innerHTML = button.name;
            buttons[i].id = button.id;
            //Slots without an id are not used by the template
            buttons[i].style.visibility = button.id ? "visible" : "hidden";
        }
        document.getElementById("job_panel").style.display = pages[page].isJobPage ? "" : "none";
        currentPage = page;

        UpdateLamps();
    }
}

//Mostra o estado dos botoes ligados a telemetria
function UpdateLamps() {
    for (var i = 0; i < buttons.length; i ++ ) {
        var button = pages[currentPage].button[i];
        var isOn = button.telemetry >= 0 && telemetryVars[parseInt(button.telemetry)] == 1;

        buttons[i].children[0].children[0].style.color = isOn ? button.colorOn : button.colorOff;
    }
}

//Atualiza a tela do CDU conforme a string do servidor, que contem somente os valores que mudaram
function Update(inputStream) {

	var split = inputStream.split('|');

	//Cada valor a ser atualizado é divida por um pipe
	split.forEach(function (el) {
		var segments = el.split('@');

		if (segments.length == 2) {

			var id = segments[0];
            var value = segments[1];

            if (id == "ping") {
                serverSendsPings = true;
            } else if (id == "game") {
                document.body.classList.toggle("no_game", value != "1");
            } else if (id == "job") {
                document.body.classList.toggle("no_job", value != "1");
            } else if (id.substr(0, 5) == "warn_") {
                var target = document.getElementById(id.substr(5));
                if (target)
                    target.classList.toggle("warning", value == "1");
            } else if (/^\d+$/.test(id)) {
                telemetryVars[parseInt(id)] = value;
            } else if (document.getElementById(id)) {
                document.getElementById(id).textContent = value;
            }
            
		}
    });

    UpdateLamps();
}

//Envia o pressionamento de um botao
function SendCommand(command) {
    var isDown = command.split('@')[1] == "down";

    //The page changes only when the button is pressed, otherwise releasing it would change the page again
    if (command.substr(0, 9) == "next_page") {
        if (isDown) ShowPage(currentPage + 1);
    } else if (command.substr(0, 9) == "prev_page") {
        if (isDown) ShowPage(currentPage - 1);
    } else {
        if (!DEBUG) {
            if (socketConnected)
            socket.send(command);
        } 
    }
}

//The page may change while a button is held, so the release must go to the command that was pressed
function PressButton(button) {
    button.pressedId = button.id;
    SendCommand(button.pressedId + "@down");
}

function ReleaseButton(button) {
    if (button.pressedId) {
        SendCommand(button.pressedId + "@up");
        button.pressedId = null;
    }
}

function ReleaseAllButtons() {
    for (var i = 0; i < buttons.length; i++)
        ReleaseButton(buttons[i]);
}

$(document).ready(function() {
    $('.grid_botao').on("touchstart", function(e) {
        PressButton(this);
        e.preventDefault();
    });

    $('.grid_botao').on("mousedown", function(e) {
        PressButton(this);
    });

    $('.grid_botao').on("touchend touchcancel", function(e) {
        ReleaseButton(this);
        e.preventDefault();
    });

    //The mouse may leave the button before it is released
    $(document).on("mouseup", ReleaseAllButtons);
});

function SetConnected(isConnected) {
    socketConnected = isConnected ? 1 : 0;
    document.body.classList.toggle("no_connection", !isConnected);

    //The server releases everything when the connection is lost
    if (!isConnected)
        for (var i = 0; i < buttons.length; i++)
            buttons[i].pressedId = null;
}

function Connect() {
    var newSocket = new WebSocket("ws://" + location.hostname + ":" + (parseInt(location.port) + 1) + "/");	

    socket = newSocket;
    lastMessageTime = Date.now();
    serverSendsPings = false;

    newSocket.onopen = function(e){
        if (socket == newSocket) {
            lastMessageTime = Date.now();
            SetConnected(true);
        }
    }

    //Quando receber mensagem do servidor, atualizar o CDU
    newSocket.onmessage = function (evt) {
        if (socket == newSocket) {
            lastMessageTime = Date.now();
            Update(evt.data);
        }
    };

    newSocket.onclose = function () {
        if (socket == newSocket)
            Disconnect();
    };
}

//Gives up the current connection and tries again
function Disconnect() {
    var oldSocket = socket;
    socket = null;
    SetConnected(false);

    if (oldSocket)
        oldSocket.close();

    setTimeout(function () {
        if (socket == null)
            Connect();
    }, RECONNECT_DELAY);
}

function CheckConnection() {
    if (socket == null)
        return;

    var isSilent = Date.now() - lastMessageTime > CONNECTION_TIMEOUT;

    if (isSilent && (!socketConnected || serverSendsPings))
        Disconnect();
    else if (socketConnected)
        socket.send("ping@1");
}

AddJobPage();
ShowPage(0);

//Apenas configura o socket se nao estivermos no modo debug
if (!DEBUG) {
    SetConnected(false);
    Connect();
    setInterval(CheckConnection, PING_INTERVAL);

    //After the device wakes up, the connection is usually gone
    document.addEventListener("visibilitychange", function () {
        if (document.hidden)
            ReleaseAllButtons();
        else
            CheckConnection();
    });
}
