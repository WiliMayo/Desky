# Desky

Mascota de escritorio para Windows: un gato de pixel art que persigue el cursor, pasea por
la pantalla, se echa la siesta y maúlla. Versión mejorada de EkoNeko.

## Cómo se usa

| Acción | Qué hace |
|---|---|
| Clic izquierdo sobre la mascota | Se queda quieta / vuelve a seguirte |
| Mantener pulsado y mover | Arrastrarla a otro sitio |
| Clic derecho sobre la mascota | Menú de esa mascota (piel, quitarla) y menú general |
| Icono de la bandeja | El mismo menú general; doble clic para ocultar o mostrar |

Desde el menú: añadir mascotas (hasta 8), elegir comportamiento, tamaño y velocidad,
"Siempre encima", bocadillos, iniciar con Windows y **Ajustes…** (horario de sueño).

## Comportamientos

- **Natural** (por defecto): a ratos te sigue y a ratos se aburre y se va a pasear.
  Si mueves el cursor deprisa cerca de ella mientras pasea, le pica la curiosidad y vuelve.
- **Seguir siempre el cursor**: como EkoNeko.
- **Pasear por la pantalla**: va a su aire.

En el **horario de sueño** (Ajustes…) todas se van a una esquina y duermen en fila.
Funciona con varios monitores, aunque tengan distinto escalado.

## Pieles

Hay seis de serie (Naranja, Gris, Negro, Blanco, Crema, Azul). Para crear una propia:
menú → Piel → *Abrir carpeta de pieles propias…*, crea una carpeta con el nombre de la piel y
pon dentro PNG de 32×32 con los mismos nombres que los de `Desky/Resources`
(`Eko_stand.png`, `MovDer1.png`…). Los que falten se toman del gato naranja.

## Archivos

- Ajustes: `%AppData%\Desky\settings.json`
- Pieles propias: `%AppData%\Desky\Pieles\`
- Errores inesperados: `%AppData%\Desky\error.log`

## Desarrollo

```powershell
dotnet run --project Desky\Desky.csproj              # abrir Desky
dotnet run --project Desky\Desky.csproj -- --ajustes # abrir Desky con la ventana de ajustes
dotnet run --project Desky.Simulacion                # comprobar el comportamiento sin ventanas
```

- `Desky/Pet/`: el comportamiento (`PetBrain`), animaciones, monitores y frases. No usa WPF,
  por eso `Desky.Simulacion` lo puede probar.
- `Desky/PetManager.cs`: reloj común, varias mascotas, menús y ajustes.
- `Desky/PetWindow.xaml`, `BubbleWindow.xaml`, `SettingsWindow.xaml`: las ventanas.
- `Desky/Interop/NativeMethods.cs`: llamadas a Windows (todo en píxeles físicos).

"Iniciar con Windows" registra la ruta del `.exe` que esté abierto. Si lo activas desde
`bin\Debug`, al recompilar sigue funcionando; si mueves el programa, vuelve a activarlo.
