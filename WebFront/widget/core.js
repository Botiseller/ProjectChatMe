//ChatMe en el sitio de un negocio. El negocio pega estas dos lineas:
//
//    <script src="https://app.chatme.biz/widget/core.js" async></script>
//    <chat-me key="{WidgetId}"></chat-me>
//
//Este script solo pone el iframe y le cambia el tamano. Todo lo que se ve (la burbuja, el chat, el login) lo dibuja
//la pantalla /widget/{key}, que es de ChatMe y corre en su dominio: asi el chat usa la misma sesion que app.chatme.biz
//y este archivo casi no cambia (el navegador del visitante lo cachea, y un cambio aca tarda en llegarle).
(function () {
    //De donde se cargo este script: ahi mismo vive la pantalla del widget. Se lee ahora porque currentScript solo
    //existe mientras el script se esta ejecutando.
    var origen = new URL(document.currentScript.src).origin;

    //El sitio puede haber pegado el script dos veces; registrar el mismo tag dos veces tira error.
    if (window.customElements.get('chat-me')) return;

    var margen = 16;
    var burbuja = 64;

    //Custom element y no "buscar el tag al cargar": el navegador avisa cuando aparece un <chat-me>, este antes o
    //despues del script, y tambien en sitios hechos con React o Vue, donde el tag aparece despues de navegar.
    class ChatMe extends HTMLElement {

        connectedCallback() {
            if (this.iframe) return;

            var key = this.getAttribute('key');
            if (!key) return;

            var iframe = document.createElement('iframe');
            iframe.src = origen + '/widget/' + encodeURIComponent(key);
            iframe.title = 'Chat';
            //Sin microphone la nota de voz falla adentro del iframe aunque el usuario quiera dar el permiso.
            iframe.allow = 'microphone; clipboard-write';
            //Oculto hasta que la pantalla del widget avisa que cargo (ver alMensaje): si la key no existe o ChatMe no
            //responde, el sitio del negocio no muestra una burbuja con un error adentro. Tambien evita la burbuja en
            //blanco mientras carga.
            Object.assign(iframe.style, {
                display: 'none',
                position: 'fixed',
                bottom: margen + 'px',
                right: margen + 'px',
                width: burbuja + 'px',
                height: burbuja + 'px',
                border: '0',
                borderRadius: '50%',
                boxShadow: '0 8px 24px rgba(0, 0, 0, 0.2)',
                background: 'transparent',
                colorScheme: 'normal',
                zIndex: '2147483000'
            });

            this.iframe = iframe;
            this.estado = { abierto: false, posicion: 'derecha' };
            this.appendChild(iframe);

            //La pantalla del widget avisa cuando se abre o se cierra (ver avisarTamano en Models/Widget/Widget.js).
            //Solo se le cree al iframe propio: cualquier otro frame del sitio puede mandar mensajes.
            var self = this;
            this.alMensaje = function (e) {
                //Se compara el host y no el origin entero: si el negocio pego el script con http://, ChatMe redirige el
                //iframe a https:// y el origin del aviso ya no es el del script.
                if (e.source !== iframe.contentWindow || new URL(e.origin).host !== new URL(origen).host || !e.data || e.data.chatme !== 'widget') return;

                self.estado = e.data;
                self.acomodar();
                iframe.style.display = '';
            };
            this.alCambiarTamano = function () {
                self.acomodar();
            };

            window.addEventListener('message', this.alMensaje);
            window.addEventListener('resize', this.alCambiarTamano);
        }

        disconnectedCallback() {
            if (!this.iframe) return;

            window.removeEventListener('message', this.alMensaje);
            window.removeEventListener('resize', this.alCambiarTamano);
            this.iframe.remove();
            this.iframe = null;
        }

        //Cerrado, el iframe es la burbuja. Abierto, el panel; en un celular, la pantalla entera, porque un panel
        //flotante no deja lugar para escribir con el teclado abierto.
        acomodar() {
            var s = this.iframe.style;
            var lado = this.estado.posicion === 'izquierda' ? 'left' : 'right';
            var celular = window.innerWidth < 520;

            s.left = '';
            s.right = '';

            if (!this.estado.abierto) {
                s[lado] = margen + 'px';
                s.bottom = margen + 'px';
                s.width = burbuja + 'px';
                s.height = burbuja + 'px';
                s.borderRadius = '50%';
            } else if (celular) {
                s[lado] = '0';
                s.bottom = '0';
                s.width = '100%';
                s.height = '100%';
                s.borderRadius = '0';
            } else {
                s[lado] = margen + 'px';
                s.bottom = margen + 'px';
                s.width = Math.min(380, window.innerWidth - margen * 2) + 'px';
                s.height = Math.min(620, window.innerHeight - margen * 2) + 'px';
                s.borderRadius = '16px';
            }
        }
    }

    window.customElements.define('chat-me', ChatMe);
})();
