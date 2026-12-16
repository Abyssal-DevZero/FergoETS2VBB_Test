var DEBUG = false;
var socketConnected = 0;
var telemetryVars = new Array(25);
var currentPage = 0;
var pages = "";

buttons = document.getElementsByClassName("grid_botao");

$.ajax({
  url: "template.json",
  async: false,
  cache: false,
  dataType: 'json',
  success: function (response) {
    pages = response;
  }
});

function ShowPage(page) {
    if (pages[page] != null) {
        for (var i = 0; i < buttons.length; i ++ ) {
            buttons[i].children[0].children[0].innerHTML = pages[page].button[i].icon;
            buttons[i].children[0].children[1].innerHTML = pages[page].button[i].name;
            buttons[i].children[0].children[0].style.color = pages[page].button[i].colorOff;
            buttons[i].id = pages[page].button[i].id;
            //Slots without an id are not used by the template
            buttons[i].style.visibility = pages[page].button[i].id ? "visible" : "hidden";
        }
        currentPage = page;
    }
}

//Atualiza a tela do CDU conforme a string do servidor
function Update(inputStream) {

	var split = inputStream.split('|');

	//Cada valor a ser atualizado é divida por um pipe
	split.forEach(el => {
		var segments = el.split('@');

		if (segments.length == 2) {

			var id = segments[0];
            var value = segments[1];

            if (id.substr(0, 5) == "data_") {
                if (document.getElementById(id))
                    document.getElementById(id).innerHTML = value;
            } else {
                telemetryVars[parseInt(id)] = value;
            }
            
		}
    });

    for (var i = 0; i < buttons.length; i ++ ) {
        var buttonTelemetry = parseInt(pages[currentPage].button[i].telemetry);

        if (buttonTelemetry >= 0) {
            if (telemetryVars[buttonTelemetry] == 1)
                buttons[i].children[0].children[0].style.color = pages[currentPage].button[i].colorOn;
            else
                buttons[i].children[0].children[0].style.color = pages[currentPage].button[i].colorOff;
        }
        
    }
    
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

$(document).ready(function() {
    $('.grid_botao').on("touchstart", function(e) {
        PressButton(this);
        e.preventDefault();
    });

    $('.grid_botao').on("mousedown", function(e) {
        PressButton(this);
    });

    $('.grid_botao').on("touchend", function(e) {
        ReleaseButton(this);
        e.preventDefault();
    });

    $('.grid_botao').on("mouseup", function(e) {
        ReleaseButton(this);
    });
});

//Apenas configura o socket se nao estivermos no modo debug
if (!DEBUG) {
    socket = new WebSocket("ws://" + location.hostname + ":" + (parseInt(location.port) + 1) + "/");	
                
    socket.onopen = function(e){
        socketConnected = 1;
    }

    //Quando receber mensagem do servidor, atualizar o CDU
    socket.onmessage = function (evt) {
        Update(evt.data);
    };
}

ShowPage(0);