# Desky

Mascota de escritorio para Windows: un gato de pixel art que persigue el cursor, pasea por
la pantalla, se echa la siesta y maúlla. Versión mejorada de EkoNeko.

## Descargar

En [Releases](../../releases) está el zip **Desky-*versión*-win-x64.zip**. Descomprímelo donde
quieras (por ejemplo, en Documentos) y abre `Desky\Desky.exe`. No hace falta instalar nada:
funciona en Windows 10 y 11 de 64 bits. La carpeta es portable: lleva dentro su configuración
(`settings.json`) y la carpeta de pieles propias (`Pieles\`).

## Cómo se usa

| Acción | Qué hace |
|---|---|
| Clic izquierdo sobre el gato | Se queda quieto / vuelve a seguirte |
| Mantener pulsado y mover | Arrastrarlo a otro sitio |
| Clic derecho sobre el gato | Menú de ese gato (piel, quitarlo) y menú general |
| Icono de la bandeja | El mismo menú general; doble clic para ocultar o mostrar |

Desde el menú: añadir gatos (hasta 8), elegir comportamiento, tamaño y velocidad,
"Siempre encima", bocadillos, iniciar con Windows y **Ajustes…** (idioma y horario de sueño).

**Idioma:** inglés (por defecto) o español, en **Settings… / Ajustes…** → *Language / Idioma*.
Desky es macho: en español se habla de él en masculino.

## Comportamientos

- **Natural** (por defecto): a ratos te sigue y a ratos se aburre y se va a pasear.
  Si mueves el cursor deprisa cerca de él mientras pasea, le pica la curiosidad y vuelve.
- **Seguir siempre el cursor**: como EkoNeko.

Cuando te alcanza se sienta y hace cosas al azar (lamerse, rascarse, bostezar) hasta dormirse.
Si ya se durmió y alejas el cursor, la mitad de las veces se despierta para seguirte y la otra
mitad sigue durmiendo (a veces murmura algo); si sigues moviendo el cursor, vuelve a pensárselo
cada pocos segundos.
- **Pasear por la pantalla**: va a su aire.

De vez en cuando le da un **rato loco** y corre a toda velocidad de un lado a otro
(si te estaba siguiendo, después vuelve contigo).

Con **varios gatos**, cuando no te están siguiendo, a veces juegan a perseguirse, se saludan al
encontrarse o uno se va a dormir junto a otro que ya duerme.

Si llevas **5 minutos sin tocar el ratón ni el teclado**, se echan la siesta donde estén; al
volver se despiertan y te saludan.

Con un **juego, vídeo o presentación a pantalla completa** se esconden, y vuelven al cerrarlo
(se puede desactivar en Ajustes).

En el **horario de sueño** (Ajustes…) todos se van a una esquina y duermen en fila.
Funciona con varios monitores, aunque tengan distinto escalado.

## Pieles

Hay seis de serie (Naranja, Gris, Negro, Blanco, Crema, Azul). Para crear una propia:
menú → Piel → *Abrir carpeta de pieles propias…*, crea una carpeta con el nombre de la piel y
pon dentro PNG de 32×32 con los mismos nombres que los de `Desky/Resources`
(`Eko_stand.png`, `MovDer1.png`…). Los que falten se toman del gato naranja.

## Archivos

Todo se guarda en la misma carpeta que `Desky.exe`:

- Ajustes: `settings.json`
- Pieles propias: `Pieles\`
- Errores inesperados: `error.log`

Si esa carpeta no deja escribir (por ejemplo, dentro de *Archivos de programa*), Desky
funciona igual pero avisa de que no puede guardar: muévelo a una carpeta tuya, como Documentos.

Si en su carpeta aún no hay `settings.json` ni `Pieles\`, copia los que hubiera en
`%AppData%\Desky\` (donde los guardaban las versiones anteriores), sin borrarlos de allí.

## Desarrollo

```powershell
dotnet run --project Desky\Desky.csproj              # abrir Desky
dotnet run --project Desky\Desky.csproj -- --ajustes # abrir Desky con la ventana de ajustes
dotnet run --project Desky.Simulacion                # comprobar el comportamiento sin ventanas
```

Para crear el zip de un release (queda en `dist\`):

```powershell
.\publicar.ps1
```

- `Desky/Pet/`: el comportamiento (`PetBrain`), animaciones, monitores y frases. No usa WPF,
  por eso `Desky.Simulacion` lo puede probar.
- `Desky/PetManager.cs`: reloj común, varios gatos, menús y ajustes.
- `Desky/Strings.cs`: todos los textos de la interfaz, en inglés y en español.
- `Desky/PetWindow.xaml`, `BubbleWindow.xaml`, `SettingsWindow.xaml`: las ventanas.
- `Desky/Interop/NativeMethods.cs`: llamadas a Windows (todo en píxeles físicos).

"Iniciar con Windows" registra la ruta del `.exe` que esté abierto. Si lo activas desde
`bin\Debug`, al recompilar sigue funcionando; si mueves el programa, vuelve a activarlo.

## Licencia

[MIT](LICENSE).
