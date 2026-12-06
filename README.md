# EMET NDI TIMER

*(abans TimeTest NDI)* · Interfície en català, castellà i anglès (el patró NDI també surt en l'idioma triat).

App per a Windows que emet per **NDI** un patró de proves per mesurar **latència, sincronia àudio/vídeo i quadres perduts o duplicats**. La resolució i els FPS es poden ajustar.

## Què hi ha al patró

| Element | Per a què serveix |
|---|---|
| **Número gran (00..FPS-1)** | Quadre dins el segon. Si fotografies l'emissor i el receptor alhora, la diferència és la latència en quadres. |
| **Timecode SMPTE** | HH:MM:SS:FF (o `;FF` en drop-frame a 29.97/59.94). També s'envia com a timecode NDI. |
| **Cercle d'escombrat** | Fa una volta per segon i té una marca per quadre. El segment groc és el quadre actual. |
| **Escala de quadres** | Una caixa per quadre. Si al receptor una caixa salta o es repeteix, s'ha perdut o duplicat un quadre. |
| **Barra d'escombrat** | Avança un pas per quadre. Serveix per veure judder, tearing i quadres perduts. |
| **Flaix + BEEP** | Al començament de cada segon la caixa i la vora de la imatge es tornen blanques, i alhora sona un to (1 kHz per defecte) amb el mateix timecode. Serveix per mesurar la sincronia A/V. |
| **Rellotge PC (ms)** | Hora del sistema en el moment de dibuixar el quadre. Si poses el monitor de l'emissor i el del receptor en una mateixa foto, la diferència és la latència en ms. |
| **Comptador absolut** | Número de quadre des de l'inici i segons transcorreguts. |
| **Codi binari (24 bits)** | El número de quadre en blocs blanc/negre, perquè es pugui llegir automàticament (MSB a l'esquerra). |
| **Barres de color 75 %** | Referència ràpida de color i nivells. |

## Opcions

- Nom de la font NDI i grups NDI (opcional).
- Resolució: presets de 720p, 1080p, 1440p, 4K, vertical i SD, o una de personalitzada (l'amplada i l'alçada s'arrodoneixen a un número parell).
- FPS: 23.976, 24, 25, 29.97, 30, 48, 50, 59.94, 60, 100, 119.88 i 120, totes com a fraccions exactes N/D.
- Timecode drop-frame (només a 29.97 i 59.94).
- Àudio: estèreo a 48 kHz a −6 dBFS. Es pot triar la freqüència del beep i la durada del flaix/beep en quadres.
- La configuració es desa a `%AppData%\TimeTestNDI\settings.json`.

Mentre emet, el panell mostra els quadres enviats, els FPS reals, el temps de render, les connexions NDI i els retards (iteracions de més de 2,5 quadres).

## Requisits

- Windows 10/11 x64.
- **NDI Runtime** o **NDI Tools** (de https://ndi.video/tools/). L'app busca `Processing.NDI.Lib.x64.dll` a `NDI_RUNTIME_DIR_V6`, `V5` o `V4`, o a la carpeta de l'exe.

## Compilar

```powershell
dotnet publish src/TimeTestNDI/TimeTestNDI.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
```

També es pot obrir `TimeTestNDI.sln` amb Visual Studio 2022 (cal .NET 8 SDK).

Cada cop que es puja codi a `main`, GitHub Actions compila l'exe i publica una **Release** nova (v1.0.N) amb `EMET-NDI-TIMER.exe` i el zip. La trobaràs a la dreta de la pàgina del repositori, a l'apartat *Releases*.

## Com funciona

- Vídeo en BGRX amb `NDIlib_send_send_video_async_v2` i doble buffer. NDI marca el ritme (`clock_video`) i l'app té un control propi per no avançar-se mai.
- La part estàtica del patró es dibuixa una sola vegada. A cada quadre es copia la memòria i només es redibuixa el que es mou.
- L'àudio s'envia quadre a quadre, amb un nombre exacte de mostres (p. ex. 1601/1602 a 29.97) i el mateix timecode que el vídeo. El beep comença a la mostra exacta del primer quadre de cada segon.
