//Una conversacion abierta: mensajes, envio, adjuntos, notas de voz, emojis y visor de imagenes. La usan la pantalla de
//chats (Models/Chat/Chat.js) y el widget (Models/Widget/Widget.js); cada una pone lo que rodea a la conversacion.
//Se aplica sobre el ViewModel de la pantalla (ConversacionClass.call(self)) y no como un objeto aparte: asi la vista
//compartida (Views/Shared/_Conversacion.cshtml) bindea contra $root igual en las dos pantallas.
function ConversacionClass() {
    var self = this;

    var chatClass = new ChatClass();
    var archivoClass = new ArchivoClass();
    var grabadorClass = new GrabadorClass();

    //Tamano de pagina de mensajes; tiene que ser igual a MessagesPageSize de ChatManager.
    var messagesPageSize = 20;

    self.selectedChat = ko.observable(null);
    self.messages = ko.observableArray([]);
    self.loadingMessages = ko.observable(false);
    self.loadingOlder = ko.observable(false);
    self.hasMoreMessages = ko.observable(false);

    //Que chat esta abierto, publicado para el aviso de mensajes nuevos (Site/Websocket.Site.js): el aviso vive en el
    //layout, no sabe en que pantalla esta, y con el chat abierto y a la vista se tiene que callar.
    self.selectedChat.subscribe(function (chat) {
        window.ChatAbiertoId = chat ? chat.chatId() : null;
    });

    self.draft = ko.observable('');
    self.sending = ko.observable(false);
    //no se puede enviar hasta que termine de cargar el chat: si no, la carga inicial pisaria el mensaje recien enviado
    //se puede mandar con solo texto, solo archivo, o los dos juntos.
    self.canSend = ko.pureComputed(function () {
        return !!self.selectedChat() && !self.loadingMessages() && !self.sending() && (self.draft().trim().length > 0 || !!self.attachment());
    });

    //Archivo elegido (o arrastrado) en la barra de escribir, antes de mandarlo. Ver Entities/Archivo.js.
    self.attachment = ko.observable(null);
    self.dragOver = ko.observable(false);

    //Nota de voz (ver Entities/Grabador.js). canRecord se resuelve una sola vez: si el browser no tiene MediaRecorder
    //o la pagina no esta en contexto seguro, el boton de microfono directamente no se muestra.
    self.canRecord = ko.observable(grabadorClass.Supported());
    self.recording = grabadorClass.recording;
    self.recordingTime = grabadorClass.timeLabel;

    //El boton de enviar aparece cuando hay algo para mandar; si no, en su lugar va el de microfono.
    self.hasSomethingToSend = ko.pureComputed(function () {
        return self.draft().trim().length > 0 || !!self.attachment();
    });

    //Si el usuario esta viendo la conversacion. En la pantalla de chats alcanza con que la pestana este a la vista; el
    //widget lo reemplaza porque ademas el panel tiene que estar abierto (cerrado, la pestana se ve pero el chat no).
    self.Visible = function () {
        return document.visibilityState === 'visible';
    };

    self.StartRecording = function () {
        if (!self.selectedChat() || self.loadingMessages() || self.sending() || self.recording()) return;

        self.showEmojis(false);

        grabadorClass.Start().fail(function () {
            //Puede ser permiso denegado o directamente no haber microfono conectado: para el usuario es lo mismo.
            //En el widget tambien cae aca si el sitio del negocio no le da el microfono al iframe (Permissions-Policy).
            toastr.warning('No se pudo usar el micrófono. Revisá los permisos del navegador.');
        });
    };

    //Corta la grabacion y la deja adjunta en la barra, para poder escribir algo antes de mandarla o descartarla.
    self.StopRecording = function () {
        if (!self.recording()) return;

        var seconds = grabadorClass.seconds();

        grabadorClass.Stop().done(function (file) {
            self.AttachFile(file, seconds);
        }).fail(function () {
            toastr.warning('No se pudo guardar la grabación.');
        });
    };

    self.CancelRecording = function () {
        grabadorClass.Cancel();
    };

    //Al llegar al tope la grabacion se corta sola y queda adjunta, como si se hubiera tocado el boton de listo.
    grabadorClass.seconds.subscribe(function (value) {
        if (value >= grabadorClass.maxSeconds) self.StopRecording();
    });

    //URL de la imagen que se esta viendo en grande (visor a pantalla completa), o null si esta cerrado.
    self.viewerImage = ko.observable(null);

    self.OpenImage = function (message) {
        self.viewerImage(message.image);
    };

    self.CloseImage = function () {
        self.viewerImage(null);
    };

    //Deja la pantalla como antes de elegir un chat: lo que se estaba escribiendo, grabando o adjuntando pertenecia a
    //esa conversacion y no tiene por que sobrevivir a haberla cerrado.
    self.Deselect = function () {
        if (!self.selectedChat()) return;

        self.selectedChat(null);
        self.draft('');
        self.showEmojis(false);
        self.CancelRecording();
        self.RemoveAttachment();
        self.messages([]);
        self.hasMoreMessages(false);
        self.loadingOlder(false);
        self.loadingMessages(false);
    };

    //Abre la conversacion y trae sus ultimos mensajes. Devuelve la carga, para quien tenga que esperar a que la
    //conversacion este en pantalla antes de seguir (el widget manda ahi el mensaje que quedo pendiente del login).
    self.select = function (chat) {
        if (self.selectedChat() === chat) return $.Deferred().resolve().promise();

        self.selectedChat(chat);
        self.draft('');
        self.showEmojis(false);
        //Una grabacion a medias pertenece al chat en el que se empezo, no se arrastra al que se abre ahora.
        self.CancelRecording();
        self.RemoveAttachment();
        self.messages([]);
        self.hasMoreMessages(false);
        self.loadingOlder(false);
        self.loadingMessages(true);

        return chatClass.GetMessages(chat.chatId(), 0).done(function (result) {
            //si mientras cargaba se eligio otro chat, esta respuesta ya no corresponde
            if (self.selectedChat() !== chat) return;

            self.messages(result);
            self.hasMoreMessages(result.length >= messagesPageSize);

            //Recien con los mensajes en pantalla se da por leido: si la carga falla, el usuario no vio nada.
            chatClass.MarkAsRead(chat.chatId());
        }).always(function () {
            if (self.selectedChat() !== chat) return;

            self.loadingMessages(false);
            scrollChatToBottom();

            //si los 20 no llenan la pantalla no hay scroll para disparar la carga, asi que se pide la pagina anterior ya
            self.LoadOlderMessages();
        });
    };

    //Envia lo escrito en el campo, el archivo adjunto (ver Entities/Archivo.js), o los dos juntos.
    self.Send = function () {
        if (!self.canSend()) return;

        var text = self.draft().trim();
        var archivo = self.attachment();

        self.draft('');
        //Solo limpia el estado de la barra de escribir: el preview local sigue vivo para el mensaje pendiente y se
        //libera recién cuando termina el envio (ver SendMessage), no aca.
        self.attachment(null);

        self.SendMessage(text, archivo);
    };

    //Se llama al tocar un boton de respuesta rapida (Detail.Buttons) de un mensaje del negocio: manda el texto del
    //boton como si el usuario lo hubiera escrito, y ademas el boton entero, que es como el payload llega hasta el
    //webhook del proveedor (ver ChatBusinessService.SendWebhook) para que pueda disparar el evento que corresponda.
    self.SendButtonReply = function (button) {
        if (!self.selectedChat() || self.loadingMessages() || self.sending()) return;

        self.SendMessage(button.text, null, button);
    };

    //Unico envio, con o sin adjunto (archivo es opcional). El mensaje se ve al instante (pendiente, con el preview
    //local del adjunto si lo hay) y se reemplaza por el guardado cuando el server responde.
    //Publico porque el widget lo envuelve: sin sesion, en vez de mandar guarda el mensaje y pide el login.
    self.SendMessage = function (text, archivo, button) {
        var chat = self.selectedChat();
        var pending = archivo ? chatClass.PendingFileMessage(text, archivo) : chatClass.PendingMessage(text);

        self.sending(true);
        self.showEmojis(false);
        self.messages.push(pending);
        scrollChatToBottom();

        chatClass.SendMessage(chat.chatId(), text, archivo ? archivo.file : null, button).done(function (message) {
            //la lista de chats muestra el ultimo mensaje aunque se haya cambiado de chat mientras se enviaba
            chat.preview(chatClass.PreviewFor(message));
            chat.time(message.time);

            if (self.selectedChat() === chat)
                self.messages.replace(pending, message);
        }).fail(function () {
            //no se guardo: se saca el mensaje y, si el campo quedo libre, se devuelve el texto para poder reintentar
            self.messages.remove(pending);
            if (self.selectedChat() === chat && !self.draft())
                self.draft(text);
            if (archivo)
                toastr.error('No se pudo enviar el archivo. Probá de nuevo.');
        }).always(function () {
            self.sending(false);
            //el preview local ya no hace falta: el pendiente se reemplazo por el guardado o se saco
            if (archivo) archivo.Revoke();
        });
    };

    //Se llama desde el input file (change, boton de clip) y desde soltar un archivo arrastrado. Valida el archivo
    //elegido en JS, antes de subir nada, y si esta bien lo deja "adjunto" con su preview local hasta que se manda o se saca.
    self.AttachFile = function (file, seconds) {
        if (!file) return;

        var error = archivoClass.Validate(file);
        if (error) {
            toastr.warning(error);
            return;
        }

        self.RemoveAttachment();
        self.attachment(archivoClass.Attach(file, seconds));
    };

    self.RemoveAttachment = function () {
        var current = self.attachment();
        if (current) current.Revoke();
        self.attachment(null);
    };

    self.PickFile = function () {
        var input = document.getElementById('ChatFileInput');
        if (input) input.click();
    };

    //Arrastrar y soltar sobre la pantalla del chat (ver .chat-screen): dragover necesita preventDefault para habilitar
    //el drop, y dragleave chequea que se haya salido realmente del contenedor (no de un hijo interno), si no el overlay
    //de "soltá para adjuntar" titila al pasar el mouse entre los mensajes.
    self.OnDragOver = function (data, event) {
        event.preventDefault();
        self.dragOver(true);
        return false;
    };

    self.OnDragLeave = function (data, event) {
        if (event.currentTarget.contains(event.relatedTarget)) return false;
        self.dragOver(false);
        return false;
    };

    self.OnDrop = function (data, event) {
        event.preventDefault();
        self.dragOver(false);

        var files = event.originalEvent && event.originalEvent.dataTransfer ? event.originalEvent.dataTransfer.files : null;
        if (files && files.length > 0) self.AttachFile(files[0]);

        return false;
    };

    //Emojis: modal tipo WhatsApp que se abre desde la barra de escribir, flotando sobre los mensajes (no les achica el
    //espacio). Un emoji es texto: se inserta en el campo, donde esta el cursor.
    self.emojiCategories = EmojiCatalog;
    self.activeEmojiCategory = ko.observable(EmojiCatalog[0]);
    self.showEmojis = ko.observable(false);

    self.toggleEmojis = function () {
        self.showEmojis(!self.showEmojis());
    };

    self.selectEmojiCategory = function (category) {
        self.activeEmojiCategory(category);
    };

    self.InsertEmoji = function (emoji) {
        var input = document.getElementById('ChatInput');
        var text = self.draft();
        var start = input.selectionStart;
        var end = input.selectionEnd;

        //el maxlength del campo no frena los cambios hechos por codigo, asi que se respeta a mano
        if (text.length - (end - start) + emoji.length > input.maxLength) return;

        self.draft(text.slice(0, start) + emoji + text.slice(end));

        var caret = start + emoji.length;
        input.focus();
        input.setSelectionRange(caret, caret);
    };

    //Da por leido lo que haya pendiente en el chat abierto. Lo usan el visibilitychange de BindConversation, la
    //llegada de un mensaje mientras el usuario lo esta viendo y el widget al abrir el panel.
    self.MarkSelectedAsRead = function () {
        var chat = self.selectedChat();
        if (chat) chatClass.MarkAsRead(chat.chatId());
    };

    //Llega un mensaje del negocio por websocket (ver Entities/Websocket.js). Si es del chat abierto se agrega a la
    //conversacion en el momento, y se da por leido si el usuario la esta viendo. Si es de otro chat no hace nada: lo
    //que pase con los demas chats lo decide cada pantalla (la de chats actualiza la fila de la lista).
    self.OnMessageReceived = function (notification) {
        if (!notification || !notification.Message) return;

        var chat = self.selectedChat();
        if (!chat || notification.ChatId !== chat.chatId()) return;

        var message = chatClass.ToView(notification.Message);

        //Puede llegar repetido si el server reintenta: si ese id ya esta en pantalla, no se agrega de nuevo.
        var yaEsta = self.messages().some(function (m) { return m.id && m.id === message.id; });
        if (yaEsta) return;

        self.messages.push(message);
        scrollChatToBottom();

        //Solo cuenta como leido si ademas lo esta viendo: con el chat abierto en segundo plano, el mensaje esta en
        //pantalla pero el usuario no lo vio. Lo que llegue asi queda pendiente hasta que vuelva, y ahi lo marca el
        //visibilitychange de BindConversation.
        if (self.Visible())
            chatClass.MarkAsRead(chat.chatId());
    };

    function scrollChatToBottom() {
        var body = document.getElementById('ChatBody');
        if (body) body.scrollTop = body.scrollHeight;
    }

    //Se llama al hacer scroll en el chat: al llegar arriba trae los 20 mensajes anteriores al mas viejo que ya se ve.
    self.LoadOlderMessages = function () {
        var chat = self.selectedChat();
        var body = document.getElementById('ChatBody');
        var oldest = self.messages()[0];

        if (!chat || !body || !oldest) return;
        if (!self.hasMoreMessages() || self.loadingMessages() || self.loadingOlder()) return;
        if (body.scrollTop > 60) return;

        var previousHeight = body.scrollHeight;
        var previousTop = body.scrollTop;
        self.loadingOlder(true);

        chatClass.GetMessages(chat.chatId(), oldest.id).done(function (result) {
            if (self.selectedChat() !== chat) return;

            self.messages(result.concat(self.messages()));
            self.hasMoreMessages(result.length >= messagesPageSize);
        }).fail(function () {
            //sin esto, al fallar se reintentaria en cada scroll
            self.hasMoreMessages(false);
        }).always(function () {
            if (self.selectedChat() !== chat) return;

            self.loadingOlder(false);

            //los mensajes nuevos entran arriba: se corre el scroll lo que crecio el contenido para seguir viendo el mismo mensaje
            body.scrollTop = body.scrollHeight - previousHeight + previousTop;

            self.LoadOlderMessages();
        });
    };

    //Engancha la conversacion al DOM y al tiempo real. La llama cada pantalla una sola vez, despues del applyBindings
    //(los elementos tienen que existir). websocket es la conexion a la que se suma: la del layout en la pantalla de
    //chats, la propia en el widget. Hay que llamarla antes del Conectar de esa conexion (ver WebsocketClass.On).
    self.BindConversation = function (websocket) {
        if (websocket) websocket.On(WebsocketClass.Funciones.MensajeRecibido, self.OnMessageReceived);

        //El usuario vuelve a la pestana: lo que haya llegado mientras estaba afuera recien ahora lo esta viendo.
        //Sin esto, un mensaje que entro con la pestana en segundo plano quedaria sin leer aunque el chat siga abierto,
        //porque no se vuelve a pasar por select.
        $(document).on('visibilitychange', function () {
            if (self.Visible()) self.MarkSelectedAsRead();
        });

        $('#ChatBody').on('scroll', self.LoadOlderMessages);

        //El input file no es comodo de atar con data-bind: se dispara con el boton de clip (PickFile) y se lee aca.
        //Se limpia el value al final para poder elegir el mismo archivo de nuevo despues (change no dispara si no).
        $('#ChatFileInput').on('change', function () {
            self.AttachFile(this.files && this.files[0]);
            this.value = '';
        });
    };

};
