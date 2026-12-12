# 🎵 Minimal Player

Reproductor de música de escritorio para Windows, con diseño **minimalista y oscuro**. Arrastra tus canciones o carpetas, y disfruta de una portada circular que **"late" al ritmo de la música**, un visualizador de barras y controles completos de reproducción.

Está desarrollado en **C# con Windows Forms (.NET Framework 4.5)** y usa la librería **[NAudio](https://github.com/naudio/NAudio) 1.8.5** para decodificar y reproducir audio. Toda la interfaz (botones redondos, barras deslizantes, visualizador) está dibujada por código.

---

## 📸 Captura de pantalla

<p align="center">
  <img src="https://github.com/user-attachments/assets/2ae86fd4-d350-49cd-bfe0-3372ad892190" width="800" alt="Minimal Player reproduciendo música">
</p>

La ventana es de tamaño fijo (**400 × 700 px**) y se organiza de arriba abajo así:

| Zona | Qué muestra |
|------|-------------|
| **Título** | El rótulo `MINIMAL PLAYER` en la parte superior. |
| **Portada circular** | Un disco con degradado de dos colores y una nota musical (♪) en el centro. Un **halo alrededor crece y se encoge** con el volumen de la canción en cada instante. |
| **Título de la canción** | El nombre del archivo en grande y, debajo, `Pista X de Y · FORMATO` (por ejemplo, `Pista 3 de 12 · MP3`). Sin música cargada muestra *"Arrastra música aquí"*. |
| **Visualizador** | 40 barras que reaccionan a la intensidad del audio, con los colores del tema actual. |
| **Barra de progreso** | Se puede **hacer clic o arrastrar** para adelantar o retroceder. Debajo aparecen el tiempo transcurrido (izquierda) y la duración total (derecha). |
| **Controles** | De izquierda a derecha: **aleatorio**, **anterior**, **reproducir/pausa** (el botón grande), **siguiente** y **repetir lista**. Aleatorio y repetir se iluminan cuando están activos. |
| **Volumen (VOL)** | Barra deslizante para ajustar el volumen (empieza al 70 %). |
| **Lista de reproducción** | Todas las canciones cargadas. La que suena lleva una **marca de color** a la izquierda y su nombre resaltado. |
| **Botones inferiores** | `+ Archivos`, `+ Carpeta` y `Limpiar`. |

### 🎨 Colores que cambian con cada canción

Cada pista usa una de **5 combinaciones de color** (violeta–rosa, cian–violeta, naranja–rosa, verde–azul y amarillo–naranja). El color se aplica a la portada, el visualizador, las barras, el botón de reproducir y la marca de la lista, por lo que la interfaz cambia de aspecto al pasar de una canción a otra.

---

## ✨ Características

- 📂 **Arrastrar y soltar** archivos o carpetas completas sobre la ventana.
- 📁 **Añadir carpetas** con búsqueda en todas sus subcarpetas, ordenando las canciones por nombre.
- ▶️ **Reproducción continua:** al terminar una canción pasa automáticamente a la siguiente.
- 🔀 **Modo aleatorio** (evita repetir la misma pista seguida).
- 🔁 **Repetir lista:** al llegar al final vuelve a empezar; sin repetir, se detiene al terminar.
- ⏮️ **Anterior inteligente:** si la canción lleva más de 3 segundos, reinicia la pista; si no, va a la anterior.
- 📊 **Visualizador y portada animada** que responden al volumen real del audio.
- ⌨️ **Atajos de teclado** para controlarlo sin usar el ratón.
- 🎧 **Muchos formatos** de audio compatibles.
- 🛡️ Si un archivo no se puede reproducir, muestra el aviso *"No se pudo reproducir este formato en tu Windows"* en lugar de cerrarse.

---

## 🎮 Cómo se usa

1. **Agrega música:** arrastra archivos o carpetas a la ventana, o usa **`+ Archivos`** / **`+ Carpeta`**. Si la lista estaba vacía, la primera canción empieza sola.
2. **Reproduce una canción concreta** con **doble clic** en la lista.
3. **Quita una canción** seleccionándola y presionando **`Supr`**, o vacía toda la lista con **`Limpiar`**.
4. **Adelanta o retrocede** haciendo clic o arrastrando en la barra de progreso.
5. **Ajusta el volumen** con la barra **VOL**.

### ⌨️ Atajos de teclado

| Tecla | Acción |
|-------|--------|
| `Espacio` | Reproducir / pausar |
| `→` / `←` | Adelantar / retroceder 5 segundos |
| `↑` / `↓` | Subir / bajar el volumen (5 %) |
| `N` | Siguiente canción |
| `P` | Canción anterior |
| `Supr` | Quitar la canción seleccionada de la lista |

---

## 🎧 Formatos compatibles

**MP3, WAV, WMA, AAC, M4A, MP4, FLAC, OGG, OGA, OPUS, AIFF, AIF, AIFC, AC3, AMR, 3GP, ADTS, MKA, WV y MP2.**

NAudio decodifica directamente WAV, MP3 y AIFF; el resto se reproduce mediante **Media Foundation** de Windows, así que la compatibilidad depende de tu versión:

| Sistema | FLAC / OGG / Opus |
|---------|-------------------|
| Windows 10 o superior | ✅ Funcionan de forma nativa |
| Windows 7 / 8 | ⚠️ Agrega los paquetes NuGet `NAudio.Flac` y `NAudio.Vorbis` |

---

## 🧰 Tecnologías

| Tecnología | Uso |
|------------|-----|
| C# | Lenguaje principal |
| Windows Forms | Interfaz de escritorio |
| System.Drawing (GDI+) | Dibujo de la portada, el visualizador y los controles |
| [NAudio 1.8.5](https://github.com/naudio/NAudio) | Lectura, decodificación y salida de audio |
| .NET Framework 4.5 | Plataforma de ejecución |

---

## 📁 Estructura del proyecto

```
Reproductor-de-musica/
├── README.md
├── MinimalPlayer.zip           # Copia comprimida del proyecto
└── MinimalPlayer/
    ├── MinimalPlayer.sln       # Solución de Visual Studio
    ├── MinimalPlayer.csproj    # Archivo de proyecto
    ├── packages.config         # Dependencias NuGet (NAudio 1.8.5)
    ├── LEEME.txt               # Guía rápida en español
    ├── Program.cs              # Punto de entrada
    ├── MainForm.cs             # Ventana principal, lógica de reproducción y lista
    ├── Controls.cs             # Controles propios: SliderBar, RoundButton, Viz y DBPanel
    └── packages/NAudio.1.8.5/  # Librería NAudio
```

### Cómo funciona

- **`MainForm.cs`** crea la interfaz y controla el audio: usa `AudioFileReader` para leer el archivo, `WaveOutEvent` para reproducirlo y un `MeteringSampleProvider` que mide el volumen del audio ~25 veces por segundo.
- Un **temporizador de 33 ms (~30 FPS)** actualiza la barra de progreso, los tiempos, el visualizador y la animación de la portada.
- **`Controls.cs`** contiene los controles dibujados a mano:
  - `SliderBar`: barra deslizante para progreso y volumen.
  - `RoundButton`: botones redondos (reproducir, pausa, anterior, siguiente, aleatorio y repetir).
  - `Viz`: visualizador de 40 barras.
  - `DBPanel`: panel con doble búfer para evitar parpadeo.

---

## ▶️ Cómo ejecutarlo

### Requisitos

- Windows 7 o superior.
- [Visual Studio](https://visualstudio.microsoft.com/) (2012 o superior, incluida la edición Community) con soporte para **.NET Framework 4.5**.

### Pasos

1. Clona el repositorio:
   ```bash
   git clone https://github.com/Aldair-Desarrollador-de-Software/Reproductor-de-musica.git
   ```
2. Abre `MinimalPlayer/MinimalPlayer.sln` con Visual Studio.
3. Pulsa **F5** para compilar y ejecutar.

La librería NAudio ya viene incluida en la carpeta `packages/`, por lo que normalmente no hace falta instalar nada más. Si Visual Studio no la encuentra, instálala desde la **Consola del Administrador de paquetes**:

```powershell
Install-Package NAudio -Version 1.8.5
```

---

## 🛠️ Personalización

| Qué quieres cambiar | Dónde |
|---------------------|-------|
| Colores de fondo y paneles | `MainForm.cs` → `Bg`, `Panel`, `Muted` |
| Combinaciones de color por canción | `MainForm.cs` → arreglo `Accents` |
| Formatos aceptados | `MainForm.cs` → `Exts` (y el filtro de `PickFiles`) |
| Volumen inicial | `MainForm.cs` → `Value = 0.7` en la barra `vol` |
| Número de barras del visualizador | `Controls.cs` → `Bars = new float[40]` |
| Salto de las flechas ← → | `MainForm.cs` → `OnKey` (5 segundos) |

---

## 🚀 Ideas para mejorar

- Mostrar etiquetas ID3 (artista, álbum, carátula real).
- Guardar y cargar listas de reproducción.
- Ecualizador.
- Control de reproducción con las teclas multimedia del teclado.
- Ventana redimensionable y modo mini.
- Recordar la última lista, el volumen y la posición.

---

## 📄 Licencia

Proyecto con fines educativos. Usa [NAudio](https://github.com/naudio/NAudio), distribuido bajo su propia licencia (ver `packages/NAudio.1.8.5/license.txt`). Agrega aquí la licencia que prefieras para el resto del proyecto (por ejemplo, MIT).
