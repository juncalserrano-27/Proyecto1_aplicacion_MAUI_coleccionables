# Propuesta: Check-in a Eventos Universitarios

**Dominio:** 1. Check-in a eventos universitarios · **Plataforma:** .NET MAUI Hybrid Blazor
**Equipo:** Aldo Pazzi · Juncal Serrano

**Problema.** En la universidad la asistencia a conferencias, talleres y ferias de empleo se registra en papel o por lista de correo. Eso genera filas, firmas falsas ("firmo por mi amigo"), datos que nadie consolida y salones sobrevendidos porque no se sabe cuántos inscritos llegarán. La app registra el check-in con **QR + GPS** y da al organizador la asistencia **en tiempo real**.

**¿Por qué MAUI Hybrid Blazor y no las otras dos?**
- **Frente a MAUI puro:** con Hybrid hacemos la interfaz en HTML/CSS con los **tokens Fiori** (MAUI puro no tiene componentes Fiori) y reutilizamos lo que sabemos de web, sin perder el acceso nativo a la cámara, el GPS y el almacenamiento mediante **MAUI Essentials** desde servicios C#.
- **Frente a SAP Build Apps:** necesitamos **validar en un servidor propio** (distancia GPS, duplicados, cupo), **tiempo real con SignalR** y una **IA con respaldo local**, y controlar la precisión del GPS. Build Apps es más rápido para prototipar, pero da menos control sobre esa lógica y sobre el modo sin conexión.
- **Ecosistema:** todo es C# y .NET (app, API, pruebas y contratos compartidos), así que las reglas de validación se escriben una sola vez para la app y la API.

**Entidades y relaciones.**
`Evento` (nombre, tipo, fecha, lugar, capacidad, inscritos, coordenadas, radio, código QR) **1 — N** `Registro` (timestamp, latitud, longitud, distancia) **N — 1** `Asistente` (nombre, matrícula, carrera). La base de datos impide dos check-ins del mismo alumno al mismo evento.

**Capacidad del dispositivo en el flujo principal.** El organizador crea el evento fijando su ubicación con el **GPS**, y la app genera el **QR**. El asistente lo **escanea con la cámara** y la app envía el código y sus **coordenadas GPS**. El servidor calcula la distancia (Haversine, con tolerancia por la precisión del GPS) y solo acepta si está dentro del radio, en horario y con cupo. El organizador ve la llegada al instante.

**Componente de IA: predicción de no-shows.**
- **Qué hace:** en el detalle de un evento, el organizador toca *"Analizar con IA"*. El modelo estima cuántos inscritos llegarán realmente a partir del historial de eventos del mismo tipo y día de la semana, y avisa si se espera rebasar la capacidad.
- **Flujo que modifica:** la planeación del evento (cambiar de salón o cerrar inscripciones).
- **Modelo:** `openai/gpt-4o-mini` vía **OpenRouter** (`POST /chat/completions`, `response_format: json_object`). Es barato (menos de USD 0.001 por llamada), rápido y sigue bien un esquema JSON. OpenRouter permite cambiar de modelo (Gemini, Claude) sin tocar código. Se eligió un LLM y no un modelo entrenado porque el historial es pequeño y el modelo explica su estimación en lenguaje natural.
- **Request:** un *prompt* de sistema con el rol y el esquema, más un mensaje de usuario con `{ eventoNuevo: {tipo, diaSemana, inscritos, capacidad}, historial: [{tipo, diaSemana, inscritos, asistentes}] }`. Solo números agregados, sin datos personales.
- **Response:** `{ "asistenciaEsperada": int, "tasaAsistencia": 0-1, "riesgo": "Bajo|Medio|Alto", "explicacion": string }`.
- **Mapeo:** la API acota los valores (nunca más que los inscritos) y recalcula el riesgo. Se muestra en la tarjeta de IA: número esperado contra capacidad, barra, chip de riesgo, explicación y una alerta si hay sobrecupo.
- **Respaldo:** si no hay clave o la IA falla, se usa un modelo estadístico local (promedio ponderado por tipo y día), y la tarjeta indica la fuente.
