# MJ-H02.4 — Accesibilidad visual de WinForms para desarrolladores Java

## Apariencia de la aplicación y del sistema

En Swing, el Look and Feel de la aplicación y la presentación del escritorio pueden tener configuraciones diferentes. En WinForms, `Application.SetColorMode` configura el modo WinForms antes de crear controles. MouJig resuelve la paleta del contenido desde el modo efectivo y usa los colores de Windows cuando detecta un tema de contraste. La bandeja selecciona sus ICO según la apariencia del shell, que puede diferir de la aplicación.

Guardar una apariencia modifica la preferencia para el próximo lanzamiento. El cambio en vivo de la paleta requiere coordinar controles, menús, diálogos y chrome que ya tienen un handle de Windows. Mantener la aplicación abierta conserva el motor, la configuración operativa y los handles de instancia única y del atajo.

## Estado, comandos y accesibilidad

El paralelo con Swing es el modelo que alimenta una acción. `SessionDisplay` entrega el texto y el comando admitido por el motor. La ventana pinta triángulo y turquesa para Start, cuadrado y rojo para detener o cancelar la inicialización. La pulsación se valida contra el estado actual incluso si el texto visible cambió mientras el usuario interactuaba.

Un control deshabilitado delega sus colores a Windows. Para conservar el valor legible, MouJig oculta el editor original y muestra un `TextBox` nativo de solo lectura. El texto se puede recorrer con Tab y copiar. Al recuperar la admisión reaparece el mismo editor con la misma selección.

`AccessibleName` y `LiveSetting` proporcionan información a tecnologías de asistencia. MouJig solicita un anuncio al cambiar el estado o aparecer un error. El contador tiene su propio elemento y se puede consultar cuando el usuario quiere leerlo. Los nombres WinForms sirven en código. Para escribir automatización de UI, primero hay que inspeccionar los identificadores y patrones que el proveedor de Windows expone en ejecución.

## Layout y recursos

`TableLayoutPanel` distribuye como una grilla de Swing con celdas que pueden crecer según el contenido. El viewport desplaza la configuración cuando falta altura. La fila con las acciones queda acoplada al borde inferior. WinForms escala los formularios por DPI y Windows aporta las escalas efectivas por monitor.

Los símbolos Start y Stop se dibujan para el DPI efectivo. MainForm es dueño de la imagen y la libera al sustituirla o cerrar. La bandeja reutiliza los ICO por variante, estado y tamaño hasta el cierre. Las capturas permiten observar layout y dibujo. Las pruebas de contraste calculado y las pruebas de propiedad de recursos cubren aspectos que una captura no puede demostrar. [Matriz visual y de accesibilidad](../testing/VISUAL_ACCESSIBILITY_MATRIX.md)
