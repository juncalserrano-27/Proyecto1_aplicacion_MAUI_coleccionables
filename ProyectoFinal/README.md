# Check-in a Eventos Universitarios

Proyecto final de **Desarrollo para Plataformas Móviles II**. Es el **Dominio 1** sobre la plataforma **.NET MAUI Hybrid Blazor**.

La universidad registra la asistencia a conferencias, talleres y ferias en papel. Con esta app:
- **El organizador** crea el evento y la app genera un **QR único**.
- **El asistente** escanea el QR al llegar. La app manda su **ubicación GPS** y el servidor valida que esté en el lugar.
- **El organizador** ve en **tiempo real** quién llegó.
- **La IA** predice cuántos inscritos llegarán realmente (*no-shows*) y avisa si se rebasará la capacidad.

## Cómo se usa (3 pestañas)

| Pestaña | Quién la usa | Para qué |
|---|---|---|
| **Eventos** | Organizador | Ver eventos (en curso, próximos y terminados), crear uno con **Nuevo evento** y abrir su detalle: **QR** para proyectar, **llegadas en vivo** y **predicción de asistencia (IA)** |
| **Check-in** | Asistente | Al llegar, **escanear el QR** (cámara o imagen; o teclear el código). La app toma el **GPS** y el servidor registra la llegada si estás en el lugar |
| **Mi perfil** | Asistente | Identificarse con la matrícula (**Ya estoy registrado**) o darse de alta (**Soy nuevo**). Se guarda en el teléfono |

**Flujo completo:**
1. El organizador crea el evento en el lugar con "Usar mi ubicación".
2. Proyecta el QR.
3. Cada alumno entra a Mi perfil una sola vez y luego hace Check-in.
4. El organizador ve las llegadas aparecer solas en el detalle del evento.

## Arquitectura

```
ProyectoFinal/
├── CheckInEventos.sln
├── CheckInEventos.Shared/   → DTOs, reglas de validación y lógica de dominio (compartido)
├── CheckInEventos.Api/      → ASP.NET Core: OData + Minimal APIs + SignalR + EF Core (SQLite) + IA
├── CheckInEventos.Movil/    → App .NET MAUI Hybrid Blazor (BlazorWebView + Fiori)
└── CheckInEventos.Tests/    → Pruebas unitarias (xUnit)
```

| Capa | Tecnologías |
|---|---|
| App | .NET MAUI Hybrid Blazor, componentes Razor, `AddHttpClient<T>`, MAUI Essentials (Geolocation, MediaPicker, Share, Preferences), ZXing + SkiaSharp (leer QR), QRCoder (generar QR), SignalR Client |
| API | ASP.NET Core, OData (`$filter`, `$expand`, `$orderby`, `$select`, `$count`), Minimal APIs con validación y ProblemDetails, SignalR, EF Core + SQLite |
| IA | LLM por OpenRouter (`openai/gpt-4o-mini`) con respaldo en un modelo estadístico local |
| Diseño | SAP Fiori Horizon: theming parameters oficiales, fuente 72, SAP-icons |

## Cómo correrlo

**Requisitos:** .NET 10 SDK y Visual Studio 2026 o 2022 17.14+, con las cargas de trabajo *.NET MAUI* y *ASP.NET*.

1. **API** (puerto 5090):
   ```bash
   cd ProyectoFinal/CheckInEventos.Api
   dotnet run --launch-profile http
   ```
   La primera vez crea `checkin.db` con 150 alumnos, el historial de 12 eventos, un evento en curso y 3 próximos.
   Para probarla en el navegador: `http://localhost:5090/odata/Eventos?$expand=Registros`.

2. **IA real (opcional):** sin clave, la predicción usa el modelo local, que es un mock funcional. Para usar el LLM:
   ```bash
   cd ProyectoFinal/CheckInEventos.Api
   dotnet user-secrets set "OpenRouter:ApiKey" "<tu clave de openrouter.ai>"
   ```
   La clave queda fuera del repositorio. Lo que use la app se ve en la tarjeta de IA ("Fuente").

3. **App:** abre `CheckInEventos.sln`, elige `CheckInEventos.Movil` y córrelo en **Windows Machine** o en el **emulador de Android**.
   - En Android la app usa `10.0.2.2:5090` para llegar a la API de la PC.
   - **GPS en el emulador:** *Extended controls → Location*, pon las coordenadas del evento.
   - **QR en el emulador:** *Extended controls → Camera → Virtual scene images*, carga la imagen del QR (se obtiene con el botón "Compartir QR"). También funciona "Elegir imagen del QR" o teclear el código.

4. **Pruebas:**
   ```bash
   cd ProyectoFinal/CheckInEventos.Tests
   dotnet test
   ```

**Para la demo en Windows:** el GPS de una PC es aproximado. Crea el evento con **"Usar mi ubicación"** desde la misma PC; así el check-in coincide con el punto del evento.

## Requisitos del proyecto → dónde están

| Requisito | Implementación |
|---|---|
| 2+ entidades con relación | `Evento 1—N Registro N—1 Asistente` (`Api/Modelos/Entidades.cs`, `Datos/CheckInContext.cs`) |
| Lista → detalle con ID como parámetro | `Pages/Eventos.razor` → `Pages/EventoDetalle.razor` (`@page "/eventos/{Id:int}"`, carga en `OnParametersSetAsync`) |
| Formulario con validación | `Pages/NuevoEvento.razor` y registro de alumno en `Pages/Perfil.razor`, ambos con `EditForm` + `DataAnnotationsValidator`. Las reglas están en `Shared/Dtos/NuevoEventoDto.cs` y la API las vuelve a validar |
| Capacidad del dispositivo con sentido | **QR** (`QrLectorService`: cámara o imagen) + **GPS** (`UbicacionService`), validados en el servidor (`CheckInService`) |
| Datos desde un backend | OData propio (`/odata/Eventos`, `/odata/Asistentes`, `/odata/Registros`) |
| Diseño coherente con la plataforma | Tokens Fiori en `wwwroot/css/app.css`, Shell Bar, Icon Tab Bar, Object Status, Object Page, Footer Toolbar |
| Componente de IA | `Api/Servicios/Prediccion/` → tarjeta "Predicción de asistencia (IA)" en el detalle |

## Seguridad (OWASP Mobile)
- **Validación en el servidor:** el QR, el horario, la matrícula, los duplicados, el cupo y la distancia GPS se revisan en la API. La app no puede saltárselos.
- **Secretos fuera de la app:** la clave de la IA vive en la API (*user-secrets*), nunca en el dispositivo ni en Git.
- **Integridad en la BD:** índices únicos (un check-in por alumno y evento, un código por evento).
- **Datos mínimos a la IA:** solo se envían números agregados (tipo, día, inscritos y asistentes), sin nombres ni matrículas.
- **Pendiente para producción:** HTTPS y autenticación (roles de organizador y asistente). La demo usa HTTP local y la matrícula guardada en el dispositivo.
