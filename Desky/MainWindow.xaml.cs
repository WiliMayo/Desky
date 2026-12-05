using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Desky
{
    public partial class MainWindow : Window
    {
        // ---- Sprites (se cargan desde carpeta Recursos) ----
        private BitmapImage Eko_stand, Eko_lame, Eko_rasca, Eko_rasca2, Eko_bostezo, Neko_dormido1, Neko_dormido2;
        private BitmapImage MovSup1, MovSup2, MovInf1, MovInf2;
        private BitmapImage MovDer1, MovDer2, MovIsq1, MovIsq2;
        private BitmapImage MovSupDer1, MovSupDer2, MovInfDer1, MovInfDer2;
        private BitmapImage MovInfIsq1, MovInfIsq2, MovSupIsq1, MovSupIsq2;

        // ---- Configuración de movimiento ----
        private const double MoveSpeed = 2.5;          // píxeles por tick (60 FPS)
        private const double StopDistance = 10.0;      // distancia mínima al cursor para detenerse
        private bool isMoving = true;                  // true = persigue el cursor
        private double currentAngle = 0;               // ángulo actual (0-360)
        private int frameCounter = 0;                  // para alternar sprites de movimiento

        // ---- Temporizadores ----
        private DispatcherTimer moveTimer;             // actualiza posición (~60 FPS)
        private DispatcherTimer spriteTimer;           // cambia el fotograma al moverse
        private DispatcherTimer idleTimer;             // animación ociosa cuando está quieto

        // ---- Máquina de estados idle (igual que el código original) ----
        private int frm = 0;                           // fotograma actual de la animación idle

        // ---- P/Invoke para obtener la posición del cursor ----
        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int X;
            public int Y;
        }

        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out POINT lpPoint);

        public MainWindow()
        {
            InitializeComponent();
            LoadSprites();
            SetupTimers();
            this.Loaded += (s, e) => CenterWindow();
        }

        // ===================== CARGA DE SPRITES =====================
        private void LoadSprites()
        {
            Eko_stand = LoadFromResource("Eko_stand.png");
            Eko_lame = LoadFromResource("Eko_lame.png");
            Eko_rasca = LoadFromResource("Eko_rasca.png");
            Eko_rasca2 = LoadFromResource("Eko_rasca2.png");
            Eko_bostezo = LoadFromResource("Eko_bostezo.png");
            Neko_dormido1 = LoadFromResource("Neko_dormido1.png");
            Neko_dormido2 = LoadFromResource("Neko_dormido2.png");

            MovSup1 = LoadFromResource("MovSup1.png");
            MovSup2 = LoadFromResource("MovSup2.png");
            MovInf1 = LoadFromResource("MovInf1.png");
            MovInf2 = LoadFromResource("MovInf2.png");

            MovDer1 = LoadFromResource("MovDer1.png");
            MovDer2 = LoadFromResource("MovDer2.png");
            MovIsq1 = LoadFromResource("MovIsq1.png");
            MovIsq2 = LoadFromResource("MovIsq2.png");

            MovSupDer1 = LoadFromResource("MovSupDer1.png");
            MovSupDer2 = LoadFromResource("MovSupDer2.png");
            MovInfDer1 = LoadFromResource("MovInfDer1.png");
            MovInfDer2 = LoadFromResource("MovInfDer2.png");
            MovInfIsq1 = LoadFromResource("MovInfIsq1.png");
            MovInfIsq2 = LoadFromResource("MovInfIsq2.png");
            MovSupIsq1 = LoadFromResource("MovSupIsq1.png");
            MovSupIsq2 = LoadFromResource("MovSupIsq2.png");

            // Imagen inicial
            petImage.Source = Eko_stand;
        }

        /// <summary>
        /// Carga una imagen desde la carpeta "Recursos" empaquetada como Resource.
        /// </summary>
        private BitmapImage LoadFromResource(string fileName)
        {
            string uriString = $"pack://application:,,,/Resources/{fileName}";
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.UriSource = new Uri(uriString, UriKind.Absolute);
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.EndInit();
            bitmap.Freeze(); // Seguro para usar en cualquier hilo
            return bitmap;
        }

        // ===================== TEMPORIZADORES =====================
        private void SetupTimers()
        {
            // Timer de movimiento: 60 FPS para suavidad
            moveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
            moveTimer.Tick += MoveTimer_Tick;
            moveTimer.Start();

            // Timer de cambio de sprite (alterna fotogramas mientras se mueve)
            spriteTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(230) };
            spriteTimer.Tick += SpriteTimer_Tick;
            spriteTimer.Start();

            // Timer de inactividad (idle)
            idleTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
            idleTimer.Tick += IdleTimer_Tick;
            idleTimer.Stop(); // solo se activa cuando está quieto
        }

        // Centrar la ventana al iniciar
        private void CenterWindow()
        {
            this.Left = (SystemParameters.PrimaryScreenWidth - this.Width) / 2;
            this.Top = (SystemParameters.PrimaryScreenHeight - this.Height) / 2;
        }

        // ===================== MOVIMIENTO DIRECTO HACIA EL CURSOR =====================
        private void MoveTimer_Tick(object sender, EventArgs e)
        {
            if (!isMoving) return;

            // Obtener posición del cursor (coordenadas de pantalla)
            POINT pt;
            if (!GetCursorPos(out pt)) return;

            // Centro de la mascota
            double petCenterX = this.Left + this.Width / 2;
            double petCenterY = this.Top + this.Height / 2;

            // Vector hacia el cursor
            double dx = pt.X - petCenterX;
            double dy = pt.Y - petCenterY;
            double distance = Math.Sqrt(dx * dx + dy * dy);

            // Si está lo suficientemente cerca, detenerse
            if (distance <= StopDistance)
            {
                StopMoving();
                return;
            }

            // Normalizar dirección
            double dirX = dx / distance;
            double dirY = dy / distance;

            // Calcular ángulo para seleccionar sprite (0° = derecha, antihorario)
            currentAngle = Math.Atan2(dy, dx) * (180.0 / Math.PI);
            if (currentAngle < 0) currentAngle += 360;

            // Nueva posición con límites del área de trabajo
            double newLeft = this.Left + dirX * MoveSpeed;
            double newTop = this.Top + dirY * MoveSpeed;

            var workArea = SystemParameters.WorkArea;
            if (newLeft < workArea.Left) newLeft = workArea.Left;
            if (newLeft + this.Width > workArea.Right) newLeft = workArea.Right - this.Width;
            if (newTop < workArea.Top) newTop = workArea.Top;
            if (newTop + this.Height > workArea.Bottom) newTop = workArea.Bottom - this.Height;

            this.Left = newLeft;
            this.Top = newTop;

            // Asegurarse de que el timer de movimiento sigue activo
            if (!moveTimer.IsEnabled) moveTimer.Start();
            // Detener idle timer por si estaba activo
            if (idleTimer.IsEnabled) idleTimer.Stop();
        }

        // ===================== SELECCIÓN DE SPRITE POR DIRECCIÓN =====================
        private void SpriteTimer_Tick(object sender, EventArgs e)
        {
            if (!isMoving) return;

            // Elegir sprite base según ángulo
            string spriteKey = GetDirectionSpriteKey(currentAngle);
            BitmapImage frame1 = GetSpriteByName(spriteKey + "1");
            BitmapImage frame2 = GetSpriteByName(spriteKey + "2");

            // Alternar entre frame1 y frame2
            petImage.Source = (frameCounter % 2 == 0) ? frame1 : frame2;
            frameCounter++;
        }

        // Devuelve el prefijo correspondiente a la dirección (sin el número final)
        private string GetDirectionSpriteKey(double angle)
        {
            // 8 direcciones: Derecha, Arriba-Derecha, Arriba, Arriba-Izquierda, Izquierda, Abajo-Izquierda, Abajo, Abajo-Derecha
            if (angle >= 337.5 || angle < 22.5) return "MovDer";     // derecha
            if (angle >= 22.5 && angle < 67.5) return "MovSupDer";   // arriba-derecha
            if (angle >= 67.5 && angle < 112.5) return "MovSup";      // arriba
            if (angle >= 112.5 && angle < 157.5) return "MovSupIsq";   // arriba-izquierda
            if (angle >= 157.5 && angle < 202.5) return "MovIsq";      // izquierda
            if (angle >= 202.5 && angle < 247.5) return "MovInfIsq";   // abajo-izquierda
            if (angle >= 247.5 && angle < 292.5) return "MovInf";      // abajo
            return "MovInfDer";                                        // abajo-derecha
        }

        // Obtiene un sprite por su nombre (ej. "MovDer1")
        private BitmapImage GetSpriteByName(string name)
        {
            switch (name)
            {
                case "Eko_stand": return Eko_stand;
                case "Eko_lame": return Eko_lame;
                case "Eko_rasca1": return Eko_rasca;
                case "Eko_rasca2": return Eko_rasca2;
                case "Eko_bostezo": return Eko_bostezo;
                case "Neko_dormido1": return Neko_dormido1;
                case "Neko_dormido2": return Neko_dormido2;
                case "MovSup1": return MovSup1;
                case "MovSup2": return MovSup2;
                case "MovInf1": return MovInf1;
                case "MovInf2": return MovInf2;
                case "MovDer1": return MovDer1;
                case "MovDer2": return MovDer2;
                case "MovIsq1": return MovIsq1;
                case "MovIsq2": return MovIsq2;
                case "MovSupDer1": return MovSupDer1;
                case "MovSupDer2": return MovSupDer2;
                case "MovInfDer1": return MovInfDer1;
                case "MovInfDer2": return MovInfDer2;
                case "MovInfIsq1": return MovInfIsq1;
                case "MovInfIsq2": return MovInfIsq2;
                case "MovSupIsq1": return MovSupIsq1;
                case "MovSupIsq2": return MovSupIsq2;
                default: return Eko_stand;
            }
        }

        // ===================== DETENER / REANUDAR MOVIMIENTO =====================
        private void StopMoving()
        {
            isMoving = false;
            moveTimer.Stop();
            spriteTimer.Stop();
            petImage.Source = Eko_stand;  // sprite de reposo
            frm = 0;
            idleTimer.Start();            // comenzar animación ociosa
        }

        private void ResumeMoving()
        {
            isMoving = true;
            idleTimer.Stop();
            moveTimer.Start();
            spriteTimer.Start();
            frameCounter = 0;
        }

        // ===================== ANIMACIÓN IDLE (MISMA LÓGICA QUE EL ORIGINAL) =====================
        private void IdleTimer_Tick(object sender, EventArgs e)
        {
            if (isMoving) return;

            // La lógica original usaba un contador frm que avanzaba cada tick del timer de idle.
            // Aquí la replicamos fielmente.
            if (frm < 3)
            {
                petImage.Source = Eko_stand;
                frm++;
            }
            else if (3 <= frm && frm < 8)
            {
                petImage.Source = (frm % 2 == 0) ? Eko_lame : Eko_stand;
                frm++;
            }
            else if (8 <= frm && frm < 13)
            {
                petImage.Source = (frm % 2 == 0) ? Eko_rasca : Eko_rasca2;
                frm++;
            }
            else if (13 <= frm && frm < 16)
            {
                if (frm == 13 || frm == 15)
                {
                    petImage.Source = Eko_stand;
                }
                else // frm == 14
                {
                    petImage.Source = Eko_bostezo;
                }
                frm++;
            }
            else // frm >= 16
            {
                if (frm == 16)
                {
                    petImage.Source = Neko_dormido1;
                    frm++;
                }
                else
                {
                    petImage.Source = Neko_dormido2;
                    frm = 16; // se mantiene en 16 para repetir dormido2
                }
            }
        }

        // ===================== EVENTOS DE RATÓN Y MENÚ CONTEXTUAL =====================
        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (isMoving)
                StopMoving();
            else
                ResumeMoving();
        }

        private void Superponer_Click(object sender, RoutedEventArgs e)
        {
            this.Topmost = !this.Topmost;
            var menuItem = (MenuItem)sender;
            menuItem.Header = this.Topmost ? "No Superponer" : "Superponer";
        }

        private void Ocultar_Click(object sender, RoutedEventArgs e)
        {
            if (this.Visibility == Visibility.Visible)
            {
                this.Visibility = Visibility.Hidden;
                ((MenuItem)sender).Header = "Mostrar";
            }
            else
            {
                this.Visibility = Visibility.Visible;
                ((MenuItem)sender).Header = "Ocultar";
            }
        }

        private void Cerrar_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }
    }
}