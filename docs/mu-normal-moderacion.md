# MU normal: moderación

> **Estado: diseño, nada programado.** Fecha: 2026-12-13. Parte de [mu-normal-mapa-de-temas.md](mu-normal-mapa-de-temas.md) §64.
> **Decidido:** la base, las reglas 1 a 140 y programarlas **por etapas (A)**: etapa 1 antes de abrir, etapa 2 en la beta y los primeros meses, etapa 3 solo si el problema aparece.
> **Sin confirmar:** plazos de guardado del chat y de los casos (§3).

## 1. Reglas generales (decidido)

- El usuario modera con revisión automática cuando no está. Sin IA de pago y sin costo.
- Lo automático solo puede frenar, silenciar, desconectar y suspender **hasta 24 horas**. La expulsión definitiva la decide el usuario.
- Todo queda registrado (también los comandos del administrador) y se puede anular.
- Lo grave avisa por correo o Discord.
- `/reportar` para los jugadores.
- Teléfonos, redes sociales (WhatsApp, YouTube, etc.), ciudades, pueblos y localidades **se permiten**. Solo se ocultan direcciones exactas.
- El PK es libre y no se modera.
- Varias cuentas propias: se permiten en la misma sala, salvo en Chaos Castle e Illusion Temple (una por casa; dos si son familia verificada).
- Macros de teclas para combo o pociones **no se castigan** mientras la persona juega. Sí los programas que juegan solos, aceleran o modifican el cliente.

## 2. Qué significa cada acción

| Sigla | Acción | Qué pasa |
|---|---|---|
| F | Frenar | La acción no se ejecuta (el mensaje no sale, el trato no se hace). No es castigo. |
| S | Silenciar | No puede escribir por un rato. |
| D | Desconectar | Se le cierra la conexión. |
| T | Suspender | No puede entrar, máximo 24 horas. |
| R | Retener | Se congela un objeto, venta o premio hasta revisarlo. |
| M | Marcar | **No castiga.** Abre un caso en la lista del usuario, con las pruebas, para que decida. |
| U | Aviso urgente | Como marcar, y además avisa al momento por correo o Discord. |
| N | No se sanciona | Solo se avisa al jugador. |

## 3. Expediente por cuenta y personaje

Pedido del usuario: registro completo de cada cuenta y personaje involucrado, con lo que pasó, lo que dijo y lo que hizo, como respaldo del castigo.

Sección «Moderación» en el panel de administración. Cada caso guarda:

| Dato | Detalle |
|---|---|
| Número, fecha y hora | |
| Involucrados | cuenta, personaje, quien denunció, afectados y cuentas de la misma IP |
| Regla | número de esta lista |
| Qué dijo | los mensajes que causaron el caso, con los anteriores y posteriores. Susurros **solo** si quien los recibió los denuncia |
| Qué hizo | acciones con hora, mapa y posición; objetos y zen movidos |
| Castigo | cuál, cuánto dura y si fue automático o manual |
| Estado | abierto, confirmado o anulado, con notas del usuario |
| Antecedentes | casos anteriores de esa cuenta |
| Apelación | lo que alega el jugador y la respuesta |

Se puede buscar por cuenta, personaje o regla.

**Propuesto (sin confirmar):** el chat público se guarda 7 días y después se borra, salvo lo copiado a un caso; los casos se guardan 1 año; las expulsiones, mientras exista el servidor. El aviso de privacidad debe decirlo. Las copias entran en el respaldo de la base.

## 4. ¿Perjudica en algo al juego?

| Riesgo | Cómo se reduce |
|---|---|
| Castigar a un inocente | castigos cortos, pruebas guardadas, apelación y anulación |
| Mucho trabajo de programación | hacerlo por etapas |
| Filtros molestos (bloquear palabras normales) | partir con pocas palabras y ajustar en la beta |
| Jugadores que se sienten vigilados | decir claramente qué se guarda; no leer susurros |
| Más datos personales guardados | plazos de borrado y aviso de privacidad |
| Peso en el servidor | guardar solo lo necesario; no revisar cada paso (sin medir) |

**Etapas (decidido el 2026-12-13, opción A):** 1 = antes de abrir; 2 = durante la beta y los primeros meses; 3 = solo si el problema aparece.

## 5. Lista

### Base (decidida), etapa 1

Spam y mensajes repetidos (F, S) · publicidad de otros servidores y enlaces (F, S) · insultos y contenido sexual u odioso (F, S) · acoso (M) · estafas (F, M) · nombres ofensivos (F) · trampas y velocidad (D, M) · duplicación y zen anormal (U) · venta por dinero real (M).

### 1 a 40 (decididas)

| N.º | Qué | Acción | Etapa |
|---|---|---|---|
| 1 | Pedir datos o encuentros a otros, sobre todo a menores | U, S | 1 |
| 2 | Publicar la dirección exacta de alguien | F, S | 1 |
| 3 | Amenazas reales o mensajes de autolesión | U | 1 |
| 4 | Invitaciones repetidas a grupo, gremio, duelo o comercio | F | 2 |
| 5 | Susurros no deseados (bloquear a la persona) | F | 1 |
| 6 | Intentos repetidos de contraseña | F | 1 |
| 7 | Posible cuenta robada | R, M | 2 |
| 8 | Registro masivo de cuentas | F | 1 |
| 9 | Venta o préstamo de cuentas | M | 3 |
| 10 | Nombres que imiten al administrador | F | 1 |
| 11 | Entrar quieto a un evento para cobrar | F (sin premio) | 2 |
| 12 | Cuentas propias en Chaos Castle o Illusion Temple | F | 1 |
| 13 | Victorias arregladas entre cuentas | M | 3 |
| 14 | Desconectarse para no morir (queda 10 segundos) | F | 1 |
| 15 | Pegar a través de paredes u otros errores | M | 1 |
| 16 | Programas que juegan solos | D, M | 2 |
| 17 | Mercado usado para pasar zen con precios absurdos | R, M | 2 |
| 18 | Cambiar el objeto a último momento en un trato | F | 1 |
| 19 | Inundar el servidor con mensajes del programa | D | 1 |
| 20 | Denuncias falsas repetidas | F (pesan menos) | 3 |
| 21 | Peleas de política o religión en el chat general | S | 3 |
| 22 | Mayúsculas y letras repetidas | F | 2 |
| 23 | Abuso del anuncio global | F | 2 |
| 24 | Rifas y apuestas con zen u objetos | M | 3 |
| 25 | Grupo de WhatsApp o Discord (mismas reglas, a mano) | N | 1 |
| 26 | Tirar muchos objetos al suelo | F | 2 |
| 27 | Tapar portales o NPC | F (mover) | 2 |
| 28 | Tiendas personales que estorban | F | 3 |
| 29 | Crear y disolver gremios sin parar | F | 3 |
| 30 | Nombres con símbolos ilegibles | F | 1 |
| 31 | Cliente modificado | F (no entra), M | 2 |
| 32 | Stats u objetos imposibles | T, U | 1 |
| 33 | VPN para saltarse límites | M | 2 |
| 34 | Cuenta nueva estando suspendido | F | 1 |
| 35 | Error usado para repetir premios | R, U | 1 |
| 36 | Entregar objetos sin recibir nada | N | 2 |
| 37 | Anular el pago de un VIP recibido | F (quitar VIP), M | 1 |
| 38 | Guerras o Castle Siege arreglados | M | 3 |
| 39 | Cobrar por subirle la cuenta a otro | M | 3 |
| 40 | Acaparar para inflar precios | M | 3 |

### 41 a 140 (decididas con las etapas)

#### Chat y comunicación

| N.º | Qué | Acción | Etapa |
|---|---|---|---|
| 41 | El mismo susurro enviado a muchas personas | F, S | 1 |
| 42 | Anuncios de venta repetidos cada pocos segundos | F | 1 |
| 43 | Cuentas recién creadas escribiendo en el chat general (spam) | F unos minutos | 1 |
| 44 | Líneas de símbolos que tapan el chat | F | 2 |
| 45 | Explicar en el chat cómo duplicar o explotar errores | F, M | 2 |
| 46 | Insultos disfrazados con números o espacios | F, M | 2 |
| 47 | Discriminación por país o nacionalidad | S | 1 |
| 48 | Burlas repetidas después de matar a alguien | S | 2 |
| 49 | Rumores falsos de cierre o borrado del servidor | M | 3 |
| 50 | Pedir zen u objetos con insistencia a desconocidos | F | 3 |

#### Menores y bienestar

| N.º | Qué | Acción | Etapa |
|---|---|---|---|
| 51 | Jugador que dice tener menos de 14 años | U | 1 |
| 52 | Pedir fotos a otro jugador | U, S | 1 |
| 53 | Insistir a un posible menor para pasar a una conversación privada | U | 1 |
| 54 | Regalos grandes repetidos a un posible menor a cambio de favores | U | 2 |
| 55 | Varios humillando a la misma persona | M | 2 |
| 56 | Incitar a otro a hacerse daño | U, T | 1 |
| 57 | Difundir fotos o audios de otra persona | F, U | 2 |
| 58 | Chantaje («paga o publico») | U | 1 |
| 59 | Muchas horas seguidas conectado (aviso de descanso) | N | 3 |
| 60 | Conversaciones sexuales insistentes (denunciadas) | S | 2 |

#### Cuentas y acceso

| N.º | Qué | Acción | Etapa |
|---|---|---|---|
| 61 | Contraseña igual al usuario o demasiado simple | F | 1 |
| 62 | Escribir la propia contraseña en el chat | F | 1 |
| 63 | La misma cuenta abierta desde dos lugares a la vez | F, M | 1 |
| 64 | Cambiar correo y clave y enseguida traspasar todo | R, M | 2 |
| 65 | Correos desechables al registrarse | F | 2 |
| 66 | Cuenta abandonada que vuelve y vacía todo | M | 2 |
| 67 | Crear y borrar personajes para juntar regalos de inicio | F | 1 |
| 68 | Borrar un personaje con objetos valiosos (esperar y confirmar por correo) | R | 1 |
| 69 | Intentos repetidos de la clave del almacén | F | 1 |
| 70 | Reclamar como propia una cuenta ajena | M | 2 |

#### Nombres e identidad

| N.º | Qué | Acción | Etapa |
|---|---|---|---|
| 71 | Páginas web o publicidad en el nombre | F | 1 |
| 72 | Emblema de gremio ofensivo (denunciado) | M | 2 |
| 73 | Nombre casi igual al de otro jugador (l por I) | F | 1 |
| 74 | Nombre de tienda engañoso («Bless gratis») | M | 3 |
| 75 | Mensaje del gremio con insultos | F | 2 |
| 76 | Nombres de personas reales conocidas | M | 3 |
| 77 | Nombres con consignas políticas | M | 3 |
| 78 | Reservar nombres en masa para venderlos | F | 3 |
| 79 | Contenido ofensivo en el perfil de la web | F | 3 |
| 80 | Nombre vulgar descubierto después (cambio obligatorio) | F, M | 2 |

#### Comercio y mercado

| N.º | Qué | Acción | Etapa |
|---|---|---|---|
| 81 | Ofrecer objetos que no se tienen | M | 3 |
| 82 | Objeto valioso vendido por casi nada entre cuentas distintas | M | 2 |
| 83 | Precio con ceros de más o de menos (pedir confirmación) | F | 1 |
| 84 | Publicar y retirar sin parar para salir primero | F | 3 |
| 85 | Cuenta nueva que recibe mucho zen | R, M | 2 |
| 86 | Pedir trato para distraer a quien pelea | F | 3 |
| 87 | Comprarse a sí mismo para mover el precio | F (no cuenta) | 2 |
| 88 | Ganar zen comprando y vendiendo a un NPC | U | 1 |
| 89 | Objeto valioso sin origen registrado | R, U | 1 |
| 90 | Falsos intermediarios («yo te guardo el objeto») | F (aviso) | 2 |

#### Eventos y jefes

| N.º | Qué | Acción | Etapa |
|---|---|---|---|
| 91 | Inscribirse y no entrar repetidamente | F (espera) | 2 |
| 92 | Atraer monstruos para que muera un compañero | M | 3 |
| 93 | Estorbar a propósito el paso en Blood Castle | M | 3 |
| 94 | Tomar el arma del arcángel y esconderse o salir | F (se suelta) | 1 |
| 95 | Pegarle una vez al jefe solo para cobrar (pedir daño mínimo) | F | 1 |
| 96 | Cortar la conexión para no perder la entrada | F (se gasta al entrar) | 1 |
| 97 | Repartirse turnos para ganar Chaos Castle | M | 3 |
| 98 | Usar cosas no permitidas en un evento | F | 2 |
| 99 | Esconderse fuera del área jugable | F (reubicar) | 2 |
| 100 | Premio repetido al reconectarse durante la entrega | F | 1 |

#### Caza, mapas y convivencia

| N.º | Qué | Acción | Etapa |
|---|---|---|---|
| 101 | Entrar a una jaula con más resets por invocación o error | F (sacar) | 1 |
| 102 | Dañar desde fuera a quien está en una jaula | F | 1 |
| 103 | Personaje parado ocupando un punto de caza | N | 3 |
| 104 | Esconder un dorado o jefe para que nadie lo mate | F (vuelve) | 3 |
| 105 | Arrastrar monstruos fuertes a zonas de novatos | F (vuelven) | 2 |
| 106 | Entrar a la cancha solo para estorbar un partido | F (sacar) | 3 |
| 107 | Teletransportarse a zonas cerradas | F (devolver) | 1 |
| 108 | Meterse en el terreno donde no lo alcanzan (`/desatascar`) | M | 2 |
| 109 | MU Helper atacando desde zona segura | F | 2 |
| 110 | Recoger el botín de otro aprovechando errores de prioridad | M | 3 |

#### Trampas técnicas (las comprueba el servidor)

| N.º | Qué | Acción | Etapa |
|---|---|---|---|
| 111 | Atacar más rápido de lo posible | F, M | 1 |
| 112 | Habilidad fuera de alcance o que no se tiene | F, M | 1 |
| 113 | Habilidad sin maná o sin recarga | F | 1 |
| 114 | Recoger objetos desde lejos | F | 1 |
| 115 | Usar un NPC o el almacén sin estar cerca | F | 1 |
| 116 | Caminar por zonas bloqueadas | F (devolver) | 1 |
| 117 | Atacar desde zona segura | F | 1 |
| 118 | Cantidades negativas o enormes en tratos o almacén | F, U | 1 |
| 119 | Daño o defensa alterados por el programa | F, M | 2 |
| 120 | Usar el mismo objeto dos veces a la vez | F, U | 1 |

#### Gremios y Castle Siege

| N.º | Qué | Acción | Etapa |
|---|---|---|---|
| 121 | Líder ausente que deja trabado el gremio: **sin traspaso** (decidido 2026-12-14, mapa de temas §64 punto 12) | — | — |
| 122 | Expulsar miembros justo antes del premio | F (premio a quien participó) | 2 |
| 123 | Cambiar de gremio para cambiar de bando en Castle Siege | F (espera de 7 días) | 2 |
| 124 | Dos gremios del mismo dueño inscritos | F (cuenta uno) | 2 |
| 125 | Miembros de relleno para llegar al mínimo de 10 | F (pedir actividad) | 2 |
| 126 | Declaraciones de guerra repetidas a quien no acepta | F | 2 |
| 127 | Impuestos abusivos del dueño del castillo | F (tope) | 2 |
| 128 | Insultos en el chat de gremio (denunciados) | S | 2 |
| 129 | Reclutar cobrando una «cuota» | M | 3 |
| 130 | Enlaces externos en el mensaje del gremio | F | 2 |

#### Administración, web y comunidad

| N.º | Qué | Acción | Etapa |
|---|---|---|---|
| 131 | Moderador que favorece a su gremio (todo queda registrado) | M | 1 |
| 132 | Administrador que crea objetos o zen (aviso al usuario) | U | 1 |
| 133 | Intentos fallidos de entrar al panel | F, U | 1 |
| 134 | Abusar de «recuperar contraseña» para enviar correos | F | 1 |
| 135 | Descargas masivas para saturar la web | F | 2 |
| 136 | Publicar un error grave en vez de avisarlo en privado | F (ocultar) | 3 |
| 137 | Páginas o instaladores falsos que imitan el nuestro | U | 2 |
| 138 | Alguien que vende «servicios de admin» o VIP barato | U | 1 |
| 139 | Apelaciones repetidas sin información nueva | F | 3 |
| 140 | Una acción que hace caer el servidor (desactivarla) | F, U | 1 |
