# League Displays — Actualización de Contenido

## ¿Qué hace esta actualización?

Reemplaza el contenido congelado (solo 3 assets de 2021) con una webapp local
que carga **todos los splash arts** de los 172+ campeones actuales directamente
desde la CDN oficial de Riot (Data Dragon), incluyendo todos los skins.

---

## Instalación (2 pasos)

### Paso 1 — Copiar la webapp

Copia la carpeta `webapp\` a esta ruta en tu PC:

```
C:\Users\<TU_USUARIO>\AppData\Local\LolScreenSaver\screensaver\
```

La estructura final debe quedar así:
```
C:\Users\<TU_USUARIO>\AppData\Local\LolScreenSaver\
  └── screensaver\
        └── webapp\
              └── index.html
```

> **Tip rápido:** Presiona Win+R, escribe `%AppData%\..\Local\LolScreenSaver\screensaver\`
> y pega la carpeta `webapp` ahí. Si la carpeta no existe, créala.

### Paso 2 — Forzar el modo local (sin conexión al servidor de Riot)

El exe carga la URL remota primero. Para que use tu versión local, tienes dos opciones:

**Opción A (recomendada) — Bloquear el dominio en hosts:**
1. Abre Notepad como administrador
2. Abre el archivo `C:\Windows\System32\drivers\etc\hosts`
3. Añade al final:
   ```
   127.0.0.1  screensaver.riotgames.com
   127.0.0.1  screensavers.riotgames.com
   ```
4. Guarda el archivo

Así el exe no puede conectar al servidor remoto y cae al fallback local automáticamente.

**Opción B — Sin modificar nada:**
Simplemente desconecta internet cuando uses el protector de pantalla.
El exe detectará que no puede cargar la URL remota y usará tu index.html local.

---

## Cómo funciona la webapp

- Al iniciar, descarga la lista de campeones del parche actual desde `ddragon.leagueoflegends.com`
- Comienza el slideshow inmediatamente con los splash arts por defecto de cada campeón
- **En segundo plano** descarga los datos de skins de todos los campeones (en lotes de 10)
  y los va insertando en la lista de reproducción
- Resultado final: miles de imágenes incluyendo todos los skins

## Controles implícitos

| Evento       | Comportamiento                            |
|-------------|-------------------------------------------|
| Automático  | Cambia de imagen cada ~10 segundos        |
| Barra inferior | Muestra el progreso hasta el siguiente cambio |
| Puntos       | Indicador visual de posición en la lista  |

---

## Personalización

Edita `index.html` y modifica la constante `DURATION` (línea ~100) para cambiar
el tiempo entre slides (en milisegundos). Por defecto: `10000` = 10 segundos.

Para cambiar el idioma de los nombres, modifica `en_US` por tu locale en:
```
/cdn/${ver}/data/en_US/champion.json
/cdn/${ver}/data/en_US/champion/${key}.json
```
Locales disponibles: `es_ES`, `es_MX`, `pt_BR`, `fr_FR`, `de_DE`, `ko_KR`, etc.
