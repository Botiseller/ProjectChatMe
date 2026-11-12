//Texto de la burbuja de un mensaje. Se usa como data-bind="messageText: text" en lugar de html: el texto puede venir con
//HTML del bot, y ademas las direcciones que vengan sueltas en el texto se convierten en links.
//Se hace sobre los nodos de texto ya armados y no con un replace sobre el string: asi nunca se toca una URL que esta
//adentro de un atributo o de un <a> que ya vino armado.
(function () {

    var urlPattern = /(?:https?:\/\/|www\.)[^\s<>"]+/gi;

    ko.bindingHandlers.messageText = {
        update: function (element, valueAccessor) {
            ko.utils.setHtml(element, ko.unwrap(valueAccessor()));

            var walker = document.createTreeWalker(element, NodeFilter.SHOW_TEXT, null, false);
            var nodes = [];
            while (walker.nextNode()) {
                if (!$(walker.currentNode.parentNode).closest('a', element).length)
                    nodes.push(walker.currentNode);
            }

            nodes.forEach(function (node) {
                var text = node.nodeValue;
                var fragment = document.createDocumentFragment();
                var last = 0;
                var match;

                urlPattern.lastIndex = 0;
                while ((match = urlPattern.exec(text)) !== null) {
                    //La puntuacion pegada al final es del texto y no de la URL ("entra a www.x.com."). El parentesis
                    //de cierre solo se saca si la URL no abrio uno propio.
                    var url = match[0].replace(/[.,;:!?'\]]+$/, '');
                    if (url.slice(-1) === ')' && url.indexOf('(') === -1) url = url.slice(0, -1);

                    fragment.appendChild(document.createTextNode(text.slice(last, match.index)));

                    var a = document.createElement('a');
                    a.href = /^www\./i.test(url) ? 'https://' + url : url;
                    a.textContent = url;
                    fragment.appendChild(a);

                    last = match.index + url.length;
                    urlPattern.lastIndex = last;
                }

                if (last === 0) return;
                fragment.appendChild(document.createTextNode(text.slice(last)));
                node.parentNode.replaceChild(fragment, node);
            });

            //Todos en una pestana nueva, tambien los que ya venian armados: el chat (y el widget, que vive en un iframe) no
            //tiene que irse de la pagina por tocar un link.
            $(element).find('a').attr({ target: '_blank', rel: 'noopener noreferrer' });
        }
    };

})();
