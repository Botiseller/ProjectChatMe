function FactoryWidget() {
    var self = this;

    //El chat del usuario logueado con el negocio del widget (lo crea si no existia), y el clientCode para conectar el
    //websocket. Ver WidgetController.Open.
    self.Open = function (key) {
        return $.ajax({
            dataType: 'json',
            type: 'POST',
            url: '/Widget/Open',
            data: { key: key }
        });
    };

};
