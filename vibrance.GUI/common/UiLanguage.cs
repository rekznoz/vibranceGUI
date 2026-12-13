using System;
using System.Collections.Generic;
using System.Globalization;

namespace vibrance.GUI.common
{
    internal static class UiLanguage
    {
        private static readonly Dictionary<string, string[]> Translations = new Dictionary<string, string[]>
        {
            { "Exit", new[] { "Salir", "Sair" } },
            { "Updates", new[] { "Actualizaciones", "Atualizações" } },
            { "Contact", new[] { "Contacto", "Contacto" } },
            { "Starting", new[] { "Iniciando", "A iniciar" } },
            { "●  Active", new[] { "●  Activo", "●  Ativo" } },
            { "●  Inactive", new[] { "●  Inactivo", "●  Inativo" } },
            { "●  Unavailable", new[] { "●  No disponible", "●  Indisponível" } },
            { "Open", new[] { "Abrir", "Abrir" } },
            { "New version", new[] { "Nueva versión", "Nova versão" } },
            { "vibranceGUI {0} is available. Click here to open the download page.", new[] { "Ya está disponible vibranceGUI {0}. Haz clic aquí para abrir la página de descarga.", "O vibranceGUI {0} já está disponível. Clique aqui para abrir a página de transferência." } },
            { "Shortcut", new[] { "Atajo", "Atalho" } },
            { "None", new[] { "Ninguno", "Nenhum" } },
            { "Press Ctrl or Alt with a key to turn vibranceGUI on or off from any program. Backspace removes it.", new[] { "Pulsa Ctrl o Alt con una tecla para activar o desactivar vibranceGUI desde cualquier programa. Retroceso lo quita.", "Prima Ctrl ou Alt com uma tecla para ativar ou desativar o vibranceGUI a partir de qualquer programa. Retrocesso remove-o." } },
            { "That shortcut is already used by another program.", new[] { "Ese atajo ya lo usa otro programa.", "Esse atalho já está a ser usado por outro programa." } },
            { "Export or import profiles", new[] { "Exportar o importar perfiles", "Exportar ou importar perfis" } },
            { "Export profiles…", new[] { "Exportar perfiles…", "Exportar perfis…" } },
            { "Import profiles…", new[] { "Importar perfiles…", "Importar perfis…" } },
            { "vibranceGUI profiles", new[] { "Perfiles de vibranceGUI", "Perfis do vibranceGUI" } },
            { "There are no game profiles to export.", new[] { "No hay perfiles de juego para exportar.", "Não há perfis de jogo para exportar." } },
            { "The profiles were exported to {0}.", new[] { "Los perfiles se exportaron a {0}.", "Os perfis foram exportados para {0}." } },
            { "The profiles could not be exported.", new[] { "No se pudieron exportar los perfiles.", "Não foi possível exportar os perfis." } },
            { "The file does not contain vibranceGUI game profiles.", new[] { "El archivo no contiene perfiles de juego de vibranceGUI.", "O ficheiro não contém perfis de jogo do vibranceGUI." } },
            { "Import {0} profiles? {1} are new and {2} will replace the profile for the same executable.", new[] { "¿Importar {0} perfiles? {1} son nuevos y {2} sustituirán al perfil del mismo ejecutable.", "Importar {0} perfis? {1} são novos e {2} vão substituir o perfil do mesmo executável." } },
            { "{0} profiles imported.", new[] { "Se importaron {0} perfiles.", "{0} perfis importados." } },
            { "Closing...", new[] { "Cerrando…", "A fechar…" } },
            { "Desktop vibrance", new[] { "Saturación del escritorio", "Saturação do ambiente de trabalho" } },
            { "Color level when no game profile is active.", new[] { "Nivel de color sin un perfil de juego activo.", "Nível de cor sem um perfil de jogo ativo." } },
            { "Game profiles", new[] { "Perfiles de juego", "Perfis de jogo" } },
            { "Set a separate color level and display mode for each game.", new[] { "Configura el color y la resolución de cada juego.", "Define a cor e a resolução de cada jogo." } },
            { "Add running game", new[] { "Añadir juego activo", "Adicionar jogo ativo" } },
            { "Browse…", new[] { "Buscar…", "Procurar…" } },
            { "Cancel", new[] { "Cancelar", "Cancelar" } },
            { "Remove", new[] { "Eliminar", "Remover" } },
            { "Select a game to edit its profile.", new[] { "Selecciona un juego para editar su perfil.", "Seleciona um jogo para editar o perfil." } },
            { "No game profiles yet\r\nAdd a running game or browse for an executable.",
                new[] { "Aún no hay perfiles de juego\r\nAñade un juego activo o busca un ejecutable.",
                    "Ainda não há perfis de jogo\r\nAdiciona um jogo ativo ou procura um executável." } },
            { "Start with Windows", new[] { "Iniciar con Windows", "Iniciar com o Windows" } },
            { "Primary monitor only", new[] { "Solo monitor principal", "Só o monitor principal" } },
            { "Keep Windows resolution", new[] { "Mantener resolución", "Manter resolução" } },
            { "Apply the desktop level only to the primary monitor. Games always change only the monitor they run on.", new[] { "Aplica el nivel de escritorio solo al monitor principal. Los juegos siempre cambian solo el monitor en el que se ejecutan.", "Aplica o nível do ambiente de trabalho só ao monitor principal. Os jogos alteram sempre só o monitor em que estão a correr." } },
            { "Prevent game profiles from changing the display resolution.", new[] { "Impide que los perfiles cambien la resolución de pantalla.", "Impede os perfis de alterarem a resolução do ecrã." } },
            { "Desktop settings autosave", new[] { "Ajustes del escritorio con guardado automático", "Definições do ambiente de trabalho com gravação automática" } },
            { "Language", new[] { "Idioma", "Idioma" } },
            { "Your settings could not be saved. Check that the settings folder is writable.", new[] { "No se pudo guardar la configuración. Comprueba que puedes escribir en la carpeta de configuración.", "Não foi possível guardar as definições. Verifica se podes escrever na pasta de configuração." } },
            { "Registered to Autostart!", new[] { "Inicio automático activado.", "Arranque automático ativado." } },
            { "Registering to Autostart failed!", new[] { "No se pudo activar el inicio automático.", "Não foi possível ativar o arranque automático." } },
            { "Updated Autostart Path!", new[] { "Ruta de inicio automático actualizada.", "Caminho de arranque automático atualizado." } },
            { "Updating Autostart Path failed!", new[] { "No se pudo actualizar la ruta de inicio automático.", "Não foi possível atualizar o caminho de arranque automático." } },
            { "Unregistered from Autostart!", new[] { "Inicio automático desactivado.", "Arranque automático desativado." } },
            { "Unregistering from Autostart failed!", new[] { "No se pudo desactivar el inicio automático.", "Não foi possível desativar o arranque automático." } },
            { "Select a game executable", new[] { "Seleccionar un ejecutable de juego", "Selecionar um executável de jogo" } },
            { "In-game vibrance", new[] { "Saturación en el juego", "Saturação no jogo" } },
            { "In-game resolution", new[] { "Resolución en el juego", "Resolução no jogo" } },
            { "Refresh rate", new[] { "Frecuencia de actualización", "Taxa de atualização" } },
            { "Scaling mode", new[] { "Modo de escalado", "Modo de escala" } },
            { "All refresh rates", new[] { "Todas las frecuencias", "Todas as frequências" } },
            { "All scaling modes", new[] { "Todos los modos", "Todos os modos" } },
            { "No matching resolutions", new[] { "No hay resoluciones que coincidan", "Nenhuma resolução corresponde" } },
            { "The selected resolution is hidden by the filters.", new[] { "Los filtros ocultan la resolución seleccionada.", "Os filtros ocultam a resolução selecionada." } },
            { "Windowed or borderless mode only", new[] { "Solo en ventana o sin bordes", "Apenas em janela ou sem bordas" } },
            { "Change resolution in-game", new[] { "Cambiar la resolución en el juego", "Alterar a resolução no jogo" } },
            { "Settings for “{0}”", new[] { "Ajustes de «{0}»", "Definições de «{0}»" } },
            { "Save", new[] { "Guardar", "Guardar" } },
            { "Reload processes", new[] { "Recargar procesos", "Recarregar processos" } },
            { "Process explorer", new[] { "Explorador de procesos", "Explorador de processos" } },
            { "Choose a running application to add to your game profiles.", new[] { "Selecciona una aplicación abierta para añadirla a tus perfiles de juego.", "Seleciona uma aplicação aberta para a adicionar aos perfis de jogo." } },
            { "Add selected", new[] { "Añadir selección", "Adicionar seleção" } },
            { "Looking for running applications…", new[] { "Buscando aplicaciones abiertas…", "A procurar aplicações abertas…" } },
            { "No running applications found.", new[] { "No se encontraron aplicaciones abiertas.", "Não foram encontradas aplicações abertas." } },
            { "Programs", new[] { "Programas", "Programas" } },
            { "Full path", new[] { "Ruta completa", "Caminho completo" } },
            { "vibranceGUI Error", new[] { "Error de vibranceGUI", "Erro do vibranceGUI" } },
            { "You can run vibranceGUI only once at a time!", new[] { "vibranceGUI ya está en ejecución.", "O vibranceGUI já está em execução." } },
            { "No supported AMD or NVIDIA graphics adapter with an available driver was detected. Press Yes to open the support page in your browser.", new[] { "No se detectó una GPU AMD o NVIDIA compatible con un controlador disponible. Pulsa Sí para abrir la página de soporte.", "Não foi detetada uma GPU AMD ou NVIDIA compatível com um controlador disponível. Seleciona Sim para abrir a página de suporte." } },
            { "Windows reports both an AMD and an NVIDIA graphics adapter with available drivers. This version of vibranceGUI can use only one graphics provider at a time.", new[] { "Windows detectó GPU AMD y NVIDIA con controladores disponibles. Esta versión admite un fabricante a la vez.", "O Windows detetou GPU AMD e NVIDIA com controladores disponíveis. Esta versão suporta um fabricante de cada vez." } },
            { "The graphics driver could not be initialized. Press OK to open the support page.", new[] { "No se pudo inicializar el controlador gráfico. Pulsa Aceptar para abrir la página de soporte.", "Não foi possível inicializar o controlador gráfico. Seleciona OK para abrir a página de suporte." } },
            { "The NVIDIA system type could not be determined.", new[] { "No se pudo determinar el tipo de sistema NVIDIA.", "Não foi possível determinar o tipo de sistema NVIDIA." } },
            { "An unexpected error occurred. The details were saved to vibranceGUI.log.", new[] { "Se produjo un error inesperado. Los detalles se han guardado en vibranceGUI.log.", "Ocorreu um erro inesperado. Os detalhes foram guardados em vibranceGUI.log." } },
            { "Your game profiles could not be read.", new[] { "No se pudieron leer tus perfiles de juego.", "Não foi possível ler os perfis de jogo." } },
            { "Your game profiles could not be read. A copy of the file was saved as {0}.", new[] { "No se pudieron leer tus perfiles de juego. Se guardó una copia del archivo en {0}.", "Não foi possível ler os perfis de jogo. Foi guardada uma cópia do ficheiro em {0}." } },
            { "Executable not found. The profile still applies to processes with this name.", new[] { "No se encuentra el ejecutable. El perfil se sigue aplicando a los procesos con este nombre.", "Executável não encontrado. O perfil continua a aplicar-se aos processos com este nome." } },
            { "Save the changes to “{0}”?", new[] { "¿Guardar los cambios de «{0}»?", "Guardar as alterações de «{0}»?" } },
            { "vibranceGUI is still running in the notification area.", new[] { "vibranceGUI sigue activo en el área de notificación.", "O vibranceGUI continua ativo na área de notificação." } },
            { "Default", new[] { "Predeterminado", "Predefinido" } },
            { "Stretch", new[] { "Estirar", "Esticar" } },
            { "Center", new[] { "Centrar", "Centrar" } },
        };
        private static readonly string[] LanguageCodes = { "en", "es", "pt" };

        internal static int SelectedIndex { get; private set; }

        internal static void Load()
        {
            string code = new SettingsController().ReadLanguage();
            // Until the user picks a language, follow the Windows display language when it is supported.
            if (string.IsNullOrEmpty(code))
                code = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            SelectedIndex = Math.Max(0, Array.FindIndex(LanguageCodes, candidate =>
                string.Equals(code, candidate, StringComparison.OrdinalIgnoreCase)));
        }

        internal static bool Select(int index)
        {
            if (index < 0 || index >= LanguageCodes.Length)
                return false;

            SelectedIndex = index;
            return new SettingsController().SaveLanguage(LanguageCodes[index]);
        }

        internal static string Translate(string english)
        {
            string[] translation;
            int index = SelectedIndex;
            return index != 0 && Translations.TryGetValue(english, out translation)
                ? translation[index - 1] : english;
        }
    }
}
