# vibranceGUI

**Este repositorio es un fork independiente de vibranceGUI, creado originalmente por juvlarN.** [Proyecto original en GitHub](https://github.com/juv/vibranceGUI) · [juvlarN en Twitter/X](https://twitter.com/juvlarN)

Ajusta automáticamente la saturación de Windows al jugar a Counter-Strike 2 u otros juegos. vibranceGUI detecta la aplicación en primer plano y aplica el perfil correspondiente mediante **Digital Vibrance** en NVIDIA o el control de **saturación** en AMD.

## Descargar para Windows

[![Descargar ZIP para Windows x86](https://img.shields.io/badge/Descargar-Windows%20x86-238636?style=for-the-badge&logo=github&logoColor=white)](https://github.com/rekznoz/vibranceGUI/releases/latest/download/vibranceGUI-SingleExe-x86.zip)
[![Ver la última versión en GitHub](https://img.shields.io/badge/GitHub-%C3%9Altima%20versi%C3%B3n-30363D?style=for-the-badge&logo=github&logoColor=white)](https://github.com/rekznoz/vibranceGUI/releases/latest)

1. Descarga **vibranceGUI-SingleExe-x86.zip** con el botón verde o desde **Assets** en la última release.
2. Extrae el ZIP y abre **vibrance.GUI.exe**. Puedes mover el ejecutable a la carpeta que prefieras.

Requiere **Windows con .NET Framework 4.8**. Usa la compilación **x86** también en Windows de 64 bits.

## Novedades de la 2.6.0

- **Atajo de teclado.** En el campo **Atajo** del pie de la ventana, pulsa Ctrl o Alt con una tecla para activar o desactivar vibranceGUI desde cualquier programa, también con el juego abierto. **Retroceso** quita el atajo. Si otro programa ya usa esa combinación, vibranceGUI te avisa.
- **Exportar e importar perfiles.** El menú **⋯** de la tarjeta de perfiles guarda todos tus juegos en un archivo o los carga, por ejemplo, en otro equipo. Al importar, vibranceGUI te dice cuántos perfiles son nuevos y cuántos sustituirán al del mismo ejecutable, y espera tu confirmación.
- **Saturación por monitor.** El nivel del juego se aplica solo al monitor en el que se ejecuta, en NVIDIA y en AMD. **Solo monitor principal** limita el nivel del escritorio al monitor principal y deja los demás en el nivel neutro.
- **Escalado de Windows.** La ventana, los interruptores, los iconos y la lista de procesos se adaptan a la escala del monitor principal (125 %, 150 %…).
- **Los perfiles ya no se pierden.** Si el ejecutable de un juego ya no está en su ruta, el perfil se conserva y se sigue aplicando a los procesos con ese nombre. Si el archivo de perfiles está dañado, vibranceGUI guarda una copia `.bak` junto a él en lugar de vaciarlo. Si cambias de juego con cambios sin guardar, te pregunta si quieres guardarlos.
- **Juegos con el mismo nombre de ejecutable.** Si dos perfiles tienen un `.exe` con el mismo nombre, vibranceGUI usa la ruta completa para elegir el correcto.
- **AMD.** Un nivel de escritorio por debajo del neutro ya no se reinicia.
- **Errores a la vista.** Si no hay una GPU compatible o el controlador no se puede inicializar, vibranceGUI lo indica y ofrece abrir la página de soporte. Los errores inesperados se guardan en `%APPDATA%\vibranceGUI\vibranceGUI.log`.
- **Idioma y bandeja.** La primera vez, vibranceGUI usa el idioma de Windows si es español, inglés o portugués. Un aviso recuerda una sola vez que el programa sigue en el área de notificación.
- **Actualizaciones.** El botón **Actualizaciones** abre la página de la última versión. vibranceGUI no se conecta a internet por su cuenta.
- **Tema oscuro también en el atajo y los menús.**

## Qué ha mejorado en este fork (2.5.0)

- **Interfaz oscura con Krypton Toolkit.** Ventana redimensionable, tarjetas redondeadas, acentos lavanda y desplegables con flechas discretas. Los interruptores ocupan una sola fila para dejar más espacio al editor.
- **Porcentajes editables.** Escribe el valor de saturación del escritorio o del juego en el campo junto a su barra. Pulsa **Enter** o sal del campo para aplicarlo. En los perfiles, pulsa **Guardar** para conservar el cambio.
- **Pausa rápida de la saturación.** Pulsa **Activo** para volver al nivel neutro y **Inactivo** para recuperar la saturación configurada. Al cerrar vibranceGUI, la saturación vuelve al nivel neutro y se conservan tus ajustes.
- **Editor de perfiles integrado.** Al seleccionar un juego, puedes ajustar su saturación y resolución en el panel lateral. Añade un juego que esté abierto o busca su ejecutable. Guarda los cambios del perfil o cancela para recuperar los valores guardados.
- **Español, inglés y portugués.** El selector cambia el idioma al momento y recuerda la elección al volver a abrir el programa.
- **Cambios de pantalla temporales.** La resolución del perfil se aplica sin escribirla en el registro de Windows. vibranceGUI guarda el modo anterior de cada monitor y lo restaura al salir del perfil, incluso al pasar a otro monitor, o al cerrar el programa. En NVIDIA, el modo del perfil también se aplica si la saturación ya coincide.
- **Guardado más fiable.** Los ajustes del escritorio se guardan automáticamente. Los perfiles se escriben en un XML temporal y el archivo anterior solo se sustituye cuando el nuevo está completo. La interfaz muestra un aviso si falla el guardado.
- **Detección de GPU.** Windows indica qué adaptadores AMD y NVIDIA están presentes y operativos antes de que vibranceGUI compruebe sus controladores. Si ambos fabricantes están disponibles, la aplicación avisa de que esta versión solo puede usar uno a la vez.
- **Descarga en un solo EXE.** GitHub Actions compila para Windows x86 con .NET Framework 4.8, verifica el SHA-256 de la DLL de NVIDIA e incrusta las dependencias gestionadas con Costura.

## Configurar un perfil de CS2

1. Abre CS2 y pulsa **Añadir juego activo** en vibranceGUI. También puedes pulsar **Buscar…** y seleccionar el ejecutable de CS2.
2. Selecciona el perfil y ajusta **Saturación en el juego**. Si juegas en ventana o sin bordes, puedes configurar también un modo de pantalla.
3. Pulsa **Guardar**. Si seleccionas otro juego sin guardar, vibranceGUI te pregunta qué hacer con los cambios. **Mantener resolución** tiene prioridad sobre los modos de pantalla configurados en los perfiles.

La saturación del escritorio se configura por separado y se aplica cuando no hay un perfil activo. La aplicación admite NVIDIA y AMD mediante sus controladores. El soporte en portátiles NVIDIA depende de que el controlador exponga Digital Vibrance. Las GPU Intel quedan fuera del alcance de esta versión. La detección y la aplicación del perfil de CS2 se han probado en un equipo NVIDIA.

## Compilar en Windows

Instala Visual Studio 2022 o Build Tools 2022 con **Desarrollo de escritorio de .NET** y el **Developer Pack de .NET Framework 4.8**. Abre una consola de desarrollador de Visual Studio en la raíz del repositorio. [Developer Pack de Microsoft](https://learn.microsoft.com/en-us/dotnet/framework/install/guide-for-developers)

```bat
msbuild vibrance.GUI.sln /restore /m /p:Configuration=Release /p:Platform=x86 /p:SingleExe=true
```

El EXE único está en `vibrance.GUI\bin\x86\SingleExe\vibrance.GUI.exe`. Para compilar con las DLL separadas, omite `/p:SingleExe=true`. En ese caso, el resultado está en `vibrance.GUI\bin\x86\Release\`. La DLL de NVIDIA requiere un proceso x86, también en Windows de 64 bits.

También puedes compilar desde **Run workflow** si tienes acceso de escritura. Desmarca **Build the single executable** para generar **vibranceGUI-Release-x86**. Si usas ese paquete, extrae todo y mantén `lib` y `vibrance.GUI.exe.config` junto al ejecutable. [Actions → Windows build](https://github.com/rekznoz/vibranceGUI/actions/workflows/build.yml)

### Pruebas

El proyecto `vibrance.GUI.Tests` (MSTest) comprueba la búsqueda de perfiles por ruta, la exportación e importación de perfiles, los límites de saturación y el atajo de teclado. Se compila junto con la solución. Puedes ejecutar las pruebas desde el Explorador de pruebas de Visual Studio o desde la consola de desarrollador:

```bat
vstest.console.exe vibrance.GUI.Tests\bin\x86\Release\net48\vibrance.GUI.Tests.dll /Platform:x86
```

GitHub Actions las ejecuta después de compilar, en el paso **Run tests**.

### Publicar una versión

Antes de crear una release, sube la versión en `vibrance.GUI/Properties/AssemblyInfo.cs` para que el ejecutable indique la versión correcta.

### Procedencia de la DLL de NVIDIA

El ejecutable incorpora `vibrance.GUI/NVIDIA/vibranceDLL.dll`. El commit `5ee9adef0e8b04efbb1a00f53f231145cdfedefd` introdujo los bytes actuales y registra el uso de `/MT` para enlazar estáticamente el runtime de C++. El autor publicó el proyecto C/C++ por separado, con instrucciones para compilar en x86 y Unicode. [Código fuente de vibranceDLL](https://github.com/juv/vibranceDLL)

```powershell
Get-FileHash .\vibrance.GUI\NVIDIA\vibranceDLL.dll -Algorithm SHA256
```

El SHA-256 esperado es `0F229F79934F21617337C28915A9449F7B2395B20D7FB0E4A02D14277163CEA0`. La DLL carece de firma Authenticode. El hash identifica los bytes incluidos y sigue pendiente verificar la revisión del código fuente y la cadena de herramientas que los generó.

## Contribuir

Puedes abrir una incidencia o enviar un pull request en este fork. Si informas de un fallo de pantalla, incluye el modelo de GPU, la versión del controlador, los monitores conectados y los pasos para reproducirlo.

## Créditos del proyecto original

- **juvlarN**, creador de vibranceGUI y contacto original para NVIDIA. [GitHub](https://github.com/juv) · [Twitter/X](https://twitter.com/juvlarN)
- **juRiiir3**, contacto original para AMD. [Twitter/X](https://twitter.com/juRiiir3)
