# Guion del video (3 a 5 minutos)

**Antes de grabar:**
1. Corre la API. Si quieres datos limpios, borra `checkin.db` antes de arrancarla.
2. Abre la app.
3. En **Mi perfil**, captura la matrícula `UM2022010`.

---

**1. Problema y app (20 s)**
> "Hoy la asistencia a eventos de la universidad se pasa en papel. Nuestra app hace el check-in con QR y GPS, y el organizador ve en tiempo real quién llegó. La hicimos en .NET MAUI Hybrid Blazor."

**2. Lista de eventos (30 s)** · pestaña **Eventos**
- Muestra los chips En curso / Próximo / Finalizado y usa el filtro.
- Escribe algo en el buscador (filtra en el servidor con OData `$filter`).
> "Los datos vienen de nuestra API OData con SQLite, no de un arreglo en el código."

**3. Crear evento con validación y GPS (40 s)** · **Nuevo evento**
- Dale **Crear** con todo vacío: salen los errores por campo.
- Llénalo con la fecha de hoy, toca **"Usar mi ubicación (GPS)"** y créalo.
> "El formulario usa EditForm con DataAnnotations. Las mismas reglas las vuelve a validar la API."

**4. Detalle, QR e IA (50 s)** · se abre el detalle (ruta `/eventos/{id}`)
- Enseña el **QR** generado y el código.
- Abre un evento con muchos inscritos (por ejemplo, la *Feria de empleo otoño*) y toca **"Analizar con IA"**.
> "La IA estima cuántos inscritos llegarán según el historial de eventos del mismo tipo y día, y avisa si se rebasa la capacidad."

**5. Check-in con QR + GPS y tiempo real (60 s)**
- Deja abierto el detalle del evento que creaste ("En vivo").
- Ve a **Check-in** → **Escanear con la cámara** (o **Elegir imagen del QR**) → la app lee el QR, toma el GPS y registra.
- Regresa al detalle: la llegada ya aparece sola, sin recargar (SignalR).
- Intenta escanear otra vez: *"Ya habías registrado tu llegada"*.
> "La cámara lee el QR y el GPS valida que estás en el lugar. Todo se valida en el servidor."

**6. Reflexión: otra plataforma (1 min)**
> "En **SAP Build Apps** habría sido más rápido armar las pantallas y el escaneo de QR, porque tiene nodos nativos de cámara y GPS. Pero nos habría costado más validar en un servidor propio, tener tiempo real con SignalR, controlar la precisión del GPS y tener la IA con respaldo local. Además, el modo sin conexión es más limitado.
> En **MAUI puro** hubiéramos tenido el mismo acceso al dispositivo, pero rehacer la interfaz en XAML sin los componentes Fiori nos habría tomado más tiempo. Hybrid nos dio lo mejor de los dos: interfaz web con Fiori y acceso nativo al dispositivo."
