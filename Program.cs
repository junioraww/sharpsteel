using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace TerminalGame
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.CursorVisible = false;
            Console.Title = "Dungeon Crawler";
            
            Game game = new Game();
            game.Run();
        }
    }

    class Game
    {
        private bool isRunning = true;
        private Renderer renderer;
        private World world;
        private Player player;
        private int screenWidth = 80;
        private int screenHeight = 25;
        private int cameraX = 0;
        private int cameraY = 0;
        private int tickCounter = 0;
        private int level = 1;

        public Game()
        {
            renderer = new Renderer(screenWidth, screenHeight);
            StartNewGame();
        }

        private void StartNewGame()
        {
            level = 1;
            InitLevel(true);
        }

        private void InitLevel(bool resetPlayer)
        {
            renderer.DissolveEffect();
            world = new World(100, 50);
            
            if (resetPlayer)
            {
                player = new Player(world.SpawnX, world.SpawnY);
            }
            else
            {
                player.X = world.SpawnX;
                player.Y = world.SpawnY;
                player.FacingX = 0;
                player.FacingY = 1;
            }
            
            renderer.ForceClear(); 
        }

        public void Run()
        {
            while (isRunning)
            {
                HandleInput();
                Update();
                Draw();
                Thread.Sleep(20);
            }
        }

        private void HandleInput()
        {
            float dx = 0;
            float dy = 0;
            bool moved = false;

            while (Console.KeyAvailable)
            {
                ConsoleKeyInfo info = Console.ReadKey(true);
                ConsoleKey key = info.Key;
                char c = char.ToLower(info.KeyChar);

                if (key == ConsoleKey.W || c == 'ц') { dy = -0.5f; dx = 0; moved = true; } 
                else if (key == ConsoleKey.S || c == 'ы') { dy = 0.5f; dx = 0; moved = true; }

                if (key == ConsoleKey.A || c == 'ф') { dx = -1.0f; dy = 0; moved = true; } 
                else if (key == ConsoleKey.D || c == 'в') { dx = 1.0f; dy = 0; moved = true; }

                // Действия
                if (key == ConsoleKey.E || c == 'у') Action();
                if (key == ConsoleKey.H || c == 'р') UsePotion();
                
                if (key == ConsoleKey.Escape) isRunning = false;
            }

            if (moved)
            {
                player.FacingX = Math.Sign(dx);
                player.FacingY = Math.Sign(dy);

                float newX = player.X + dx;
                float newY = player.Y + dy;

                if (!world.IsWall((int)newX, (int)newY))
                {
                    player.X = newX;
                    player.Y = newY;
                }
                
                CheckDoorCollision();
            }
        }

        private void UsePotion()
        {
            // Ищем зелье в инвентаре
            int potionIndex = player.Inventory.IndexOf("Зелье");
            if (potionIndex != -1)
            {
                if (player.HP < 3)
                {
                    player.Inventory.RemoveAt(potionIndex);
                    player.HP++;
                }
            }
        }

        private void CheckDoorCollision()
        {
            if (Math.Abs(player.X - world.DoorX) < 1.0f && Math.Abs(player.Y - world.DoorY) < 1.0f)
            {
                level++;
                InitLevel(false);
            }
        }

        private void Action()
        {
            int attackDirX = player.FacingX;
            int attackDirY = player.FacingY;
            if (attackDirX == 0 && attackDirY == 0) attackDirY = 1;

            GameObject target = FindTargetInLine(attackDirX, attackDirY, 2);
            
            int slashX = (int)player.X + attackDirX;
            int slashY = (int)player.Y + attackDirY;

            if (target != null)
            {
                if (Math.Abs((int)target.X - (int)player.X) > 1 || Math.Abs((int)target.Y - (int)player.Y) > 1)
                {
                    slashX = (int)target.X;
                    slashY = (int)target.Y;
                }
            }

            world.AddEffect(new SwordSlashEffect(slashX, slashY, attackDirX, attackDirY));

            if (target is Monster monster)
            {
                monster.TakeDamage(1);
                
                // Отталкивание
                float pushX = Math.Sign(monster.X - player.X);
                float pushY = Math.Sign(monster.Y - player.Y);
                
                float nextMX = monster.X + pushX;
                float nextMY = monster.Y + pushY;

                if (!world.IsWall((int)nextMX, (int)nextMY) && world.GetMonsterAt((int)nextMX, (int)nextMY) == null)
                {
                    monster.X += pushX;
                    monster.Y += pushY;
                }

                if (monster.HP <= 0)
                {
                    world.Monsters.Remove(monster);
                    player.Score += 10;
                }
            }
            else if (target is Chest chest)
            {
                 if (!chest.IsOpen)
                {
                    chest.Open();
                    player.Inventory.Add("Зелье");
                    player.Score += 50;
                }
            }
        }

        private GameObject FindTargetInLine(int dirX, int dirY, int range)
        {
            for (int i = 1; i <= range; i++)
            {
                int cx = (int)player.X + dirX * i;
                int cy = (int)player.Y + dirY * i;
                
                Monster m = world.GetMonsterAt(cx, cy);
                if (m != null) return m;
            }

            for (int i = 1; i <= range; i++)
            {
                int cx = (int)player.X + dirX * i;
                int cy = (int)player.Y + dirY * i;
                
                Chest c = world.GetChestAt(cx, cy);
                if (c != null && !c.IsOpen) return c;
            }

            return null;
        }

        private void Update()
        {
            tickCounter++;
            
            cameraX = (int)player.X - screenWidth / 2;
            cameraY = (int)player.Y - screenHeight / 2;

            if (cameraX < 0) cameraX = 0;
            if (cameraY < 0) cameraY = 0;
            if (cameraX > world.Width - screenWidth) cameraX = world.Width - screenWidth;
            if (cameraY > world.Height - screenHeight) cameraY = world.Height - screenHeight;

            world.UpdateEffects();

            if (tickCounter % 10 == 0) 
            {
                foreach (var monster in world.Monsters)
                {
                    monster.Update(player, world);
                    
                    if (Math.Abs((int)monster.X - (int)player.X) <= 1 && 
                        Math.Abs((int)monster.Y - (int)player.Y) <= 1)
                    {
                        if (monster.CanAttack())
                        {
                            player.TakeDamage(1);
                            monster.ResetAttackCooldown();
                            
                            if (player.HP <= 0)
                            {
                                StartNewGame(); 
                            }
                        }
                    }
                }
            }
        }

        private void Draw()
        {
            renderer.ClearBuffer();
            renderer.DrawMap(world, cameraX, cameraY);
            renderer.DrawDoor(world.DoorX, world.DoorY, cameraX, cameraY);

            foreach (var chest in world.Chests) renderer.DrawObject(chest, cameraX, cameraY);
            foreach (var monster in world.Monsters) renderer.DrawObject(monster, cameraX, cameraY);
            foreach (var effect in world.Effects) renderer.DrawObject(effect, cameraX, cameraY);

            renderer.DrawObject(player, cameraX, cameraY);
            renderer.DrawUI(player, level);
            renderer.RenderFrame();
        }
    }

    class Renderer
    {
        private int width;
        private int height;
        private char[,] currentBuffer;
        private char[,] previousBuffer;
        private Random random = new Random();

        public Renderer(int w, int h)
        {
            width = w;
            height = h;
            currentBuffer = new char[width, height];
            previousBuffer = new char[width, height];
            ForceClear();

            try 
            { 
                if (OperatingSystem.IsWindows())
                {
                    Console.SetWindowSize(width + 1, height + 1);
                    Console.SetBufferSize(width + 1, height + 1);
                }
            } 
            catch { }
        }

        public void ForceClear()
        {
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    previousBuffer[x, y] = ' '; 
                    currentBuffer[x, y] = ' ';
                }
            Console.Clear();
        }

        public void DissolveEffect()
        {
            int totalPixels = width * height;
            int steps = 15;
            int pixelsPerStep = totalPixels / steps;

            for (int i = 0; i < steps; i++)
            {
                for (int j = 0; j < pixelsPerStep; j++)
                {
                    int rx = random.Next(width);
                    int ry = random.Next(height);
                    if (previousBuffer[rx, ry] != ' ')
                    {
                        Console.SetCursorPosition(rx, ry);
                        Console.Write("#");
                        previousBuffer[rx, ry] = ' ';
                    }
                }
                Thread.Sleep(5);
            }
            Console.Clear();
        }

        public void ClearBuffer()
        {
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    currentBuffer[x, y] = ' ';
        }

        public void DrawMap(World world, int camX, int camY)
        {
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int worldX = x + camX;
                    int worldY = y + camY;

                    if (worldX >= 0 && worldX < world.Width && worldY >= 0 && worldY < world.Height)
                    {
                        currentBuffer[x, y] = world.GetTile(worldX, worldY);
                    }
                }
            }
        }

        public void DrawUI(Player player, int level)
        {
            string topBar = $"Очки: {player.Score} | Этаж: {level} | [H] Лечение";
            for(int i=0; i<topBar.Length && i < width; i++) currentBuffer[i, 0] = topBar[i];

            string hpBar = $"HP: {new string('♥', player.HP)}{new string('♡', 3 - player.HP)}";
            // Добавил пробел в конце, как просил
            string invStr = "Инв: " + (player.Inventory.Count > 0 ? string.Join(", ", player.Inventory) + " " : "Пусто ");
            string bottomBar = $"{hpBar} | {invStr}";

            int y = height - 1;
            for(int i=0; i<bottomBar.Length && i < width; i++) currentBuffer[i, y] = bottomBar[i];
        }

        public void DrawDoor(int dx, int dy, int camX, int camY)
        {
            int sx = dx - camX;
            int sy = dy - camY;
            if (sx >= 0 && sx < width && sy >= 0 && sy < height)
            {
                currentBuffer[sx, sy] = 'П';
            }
        }

        public void DrawObject(GameObject obj, int camX, int camY)
        {
            int screenX = (int)obj.X - camX;
            int screenY = (int)obj.Y - camY;

            if (screenX >= 0 && screenX < width && screenY >= 0 && screenY < height)
            {
                currentBuffer[screenX, screenY] = obj.Symbol;
            }
        }

        public void RenderFrame()
        {
            int winW = Console.WindowWidth;
            int winH = Console.WindowHeight;

            for (int y = 0; y < height; y++)
            {
                if (y >= winH) break;

                for (int x = 0; x < width; x++)
                {
                    if (x >= winW) break;

                    if (currentBuffer[x, y] != previousBuffer[x, y])
                    {
                        Console.SetCursorPosition(x, y);
                        
                        char s = currentBuffer[x, y];
                        if (s == '@') Console.ForegroundColor = ConsoleColor.Green;
                        else if (s == 'M') Console.ForegroundColor = ConsoleColor.Red;
                        else if (s == '$') Console.ForegroundColor = ConsoleColor.Yellow;
                        else if (s == 'П') Console.ForegroundColor = ConsoleColor.Magenta;
                        else if (s == '-' || s == '|' || s == '/' || s == '\\') Console.ForegroundColor = ConsoleColor.Cyan;
                        else if (s == '♥') Console.ForegroundColor = ConsoleColor.Red;
                        else Console.ResetColor();

                        Console.Write(s);
                        previousBuffer[x, y] = currentBuffer[x, y];
                    }
                }
            }
            Console.ResetColor();
            try { Console.SetCursorPosition(0, 0); } catch { }
        }
    }

    abstract class GameObject
    {
        public float X { get; set; }
        public float Y { get; set; }
        public char Symbol { get; set; }

        public GameObject(float x, float y, char symbol)
        {
            X = x;
            Y = y;
            Symbol = symbol;
        }
    }

    class Player : GameObject
    {
        public int HP { get; set; } = 3;
        public int Score { get; set; } = 0;
        public List<string> Inventory { get; set; } = new List<string>();
        public int FacingX { get; set; } = 0;
        public int FacingY { get; set; } = 1;

        public Player(float x, float y) : base(x, y, '@') { }

        public void TakeDamage(int dmg)
        {
            HP -= dmg;
        }
    }

    class Monster : GameObject
    {
        public int HP { get; private set; } = 3;
        private int attackCooldown = 0;

        public Monster(float x, float y) : base(x, y, 'M') { }

        public void TakeDamage(int dmg)
        {
            HP -= dmg;
        }
        
        public bool CanAttack() 
        { 
            return attackCooldown <= 0; 
        }

        public void ResetAttackCooldown() 
        { 
            attackCooldown = 5; 
        }

        public void Update(Player target, World world)
        {
            if (attackCooldown > 0) attackCooldown--;

            int dist = Math.Abs((int)target.X - (int)X) + Math.Abs((int)target.Y - (int)Y);
            
            if (dist <= 1) return;

            if (dist < 15 && world.HasLineOfSight((int)X, (int)Y, (int)target.X, (int)target.Y))
            {
                float dx = 0;
                float dy = 0;

                if (target.X > X) dx = 0.5f; 
                else if (target.X < X) dx = -0.5f;

                if (target.Y > Y) dy = 0.5f;
                else if (target.Y < Y) dy = -0.5f;

                // Попытка пойти по диагонали
                if (TryMove(dx, dy, world)) return;
                
                // Если застряли, пробуем только по X
                if (dx != 0 && TryMove(dx, 0, world)) return;

                // Если застряли, пробуем только по Y
                if (dy != 0 && TryMove(0, dy, world)) return;
            }
        }

        private bool TryMove(float dx, float dy, World world)
        {
            float nextX = X + dx;
            float nextY = Y + dy;

            if (world.IsWall((int)nextX, (int)nextY)) return false;

            Monster other = world.GetMonsterAt((int)nextX, (int)nextY);
            if (other != null && other != this) return false;

            X += dx;
            Y += dy;
            return true;
        }
    }

    class Chest : GameObject
    {
        public bool IsOpen { get; private set; }

        public Chest(float x, float y) : base(x, y, '$') { }

        public void Open()
        {
            IsOpen = true;
            Symbol = '_';
        }
    }

    class SwordSlashEffect : GameObject
    {
        private int centerX, centerY;
        private int dirX, dirY;
        private int frame = 0;
        private bool firstTick = true;

        public bool IsFinished => frame > 2;

        public SwordSlashEffect(int cx, int cy, int dx, int dy) : base(0, 0, ' ')
        {
            centerX = cx;
            centerY = cy;
            dirX = dx;
            dirY = dy;
            UpdateFrame();
        }

        public void NextFrame()
        {
            if (firstTick)
            {
                firstTick = false;
                return;
            }
            frame++;
            UpdateFrame();
        }

        private void UpdateFrame()
        {
            int offX = 0, offY = 0;
            char sym = '*';

            if (dirY == -1)
            {
                if (frame == 0) { offX = -1; offY = -1; sym = '\\'; }
                if (frame == 1) { offX = 0;  offY = -1; sym = '|'; }
                if (frame == 2) { offX = 1;  offY = -1; sym = '/'; }
            }
            else if (dirX == 1)
            {
                if (frame == 0) { offX = 1; offY = -1; sym = '/'; }
                if (frame == 1) { offX = 1; offY = 0;  sym = '-'; }
                if (frame == 2) { offX = 1; offY = 1;  sym = '\\'; }
            }
            else if (dirY == 1) // Вниз
            {
                if (frame == 0) { offX = 1;  offY = 1; sym = '\\'; }
                if (frame == 1) { offX = 0;  offY = 1; sym = '|'; }
                if (frame == 2) { offX = -1; offY = 1; sym = '/'; }
            }
            else if (dirX == -1)
            {
                if (frame == 0) { offX = -1; offY = 1;  sym = '/'; }
                if (frame == 1) { offX = -1; offY = 0;  sym = '-'; }
                if (frame == 2) { offX = -1; offY = -1; sym = '\\'; }
            }

            X = centerX + offX;
            Y = centerY + offY;
            Symbol = sym;
        }
    }

    class World
    {
        public int Width { get; private set; }
        public int Height { get; private set; }
        public int SpawnX { get; private set; }
        public int SpawnY { get; private set; }
        public int DoorX { get; private set; }
        public int DoorY { get; private set; }
        
        public List<Monster> Monsters { get; private set; } = new List<Monster>();
        public List<Chest> Chests { get; private set; } = new List<Chest>();
        public List<SwordSlashEffect> Effects { get; private set; } = new List<SwordSlashEffect>();

        private char[,] map;
        private Random random = new Random();

        public World(int w, int h)
        {
            Width = w;
            Height = h;
            map = new char[Width, Height];
            GenerateDungeon();
        }

        public void AddEffect(SwordSlashEffect ef)
        {
            Effects.Add(ef);
        }

        public void UpdateEffects()
        {
            for (int i = Effects.Count - 1; i >= 0; i--)
            {
                Effects[i].NextFrame();
                if (Effects[i].IsFinished) Effects.RemoveAt(i);
            }
        }
        
        public Monster GetMonsterAt(int x, int y)
        {
            return Monsters.FirstOrDefault(m => (int)m.X == x && (int)m.Y == y);
        }

        public Chest GetChestAt(int x, int y)
        {
            return Chests.FirstOrDefault(c => (int)c.X == x && (int)c.Y == y);
        }

        public bool HasLineOfSight(int x0, int y0, int x1, int y1)
        {
            int dx = Math.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
            int dy = -Math.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
            int err = dx + dy, e2;

            while (true)
            {
                if (x0 == x1 && y0 == y1) break;
                if (IsWall(x0, y0) && (x0 != x1 || y0 != y1)) return false; 
                e2 = 2 * err;
                if (e2 >= dy) { err += dy; x0 += sx; }
                if (e2 <= dx) { err += dx; y0 += sy; }
            }
            return true;
        }

        private void GenerateDungeon()
        {
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                    map[x, y] = '#';

            int roomCount = random.Next(10, 20);
            List<Room> rooms = new List<Room>();

            for (int i = 0; i < roomCount; i++)
            {
                int rWidth = random.Next(5, 15);
                int rHeight = random.Next(4, 10);
                int rX = random.Next(1, Width - rWidth - 1);
                int rY = random.Next(1, Height - rHeight - 1);

                Room newRoom = new Room { X = rX, Y = rY, W = rWidth, H = rHeight };
                
                bool overlaps = false;
                foreach (var r in rooms)
                {
                    if (newRoom.Intersects(r))
                    {
                        overlaps = true;
                        break;
                    }
                }

                if (!overlaps)
                {
                    CreateRoom(newRoom);
                    
                    if (rooms.Count > 0)
                    {
                        ConnectRooms(rooms[rooms.Count - 1], newRoom);
                    }
                    else
                    {
                        SpawnX = newRoom.Center.X;
                        SpawnY = newRoom.Center.Y;
                    }
                    rooms.Add(newRoom);
                }
            }

            Room furthest = rooms[0];
            double maxDist = 0;
            foreach (var r in rooms)
            {
                double dist = Math.Pow(r.Center.X - SpawnX, 2) + Math.Pow(r.Center.Y - SpawnY, 2);
                if (dist > maxDist)
                {
                    maxDist = dist;
                    furthest = r;
                }
            }
            DoorX = furthest.Center.X;
            DoorY = furthest.Center.Y;

            foreach (var r in rooms)
            {
                if (r == rooms[0]) continue; 

                int mx = r.Center.X;
                int my = r.Center.Y;

                if (Math.Abs(mx - DoorX) <= 1 && Math.Abs(my - DoorY) <= 1) continue;

                if (random.Next(0, 100) < 50) 
                    Monsters.Add(new Monster(mx, my));
                
                int cx = r.X + 1;
                int cy = r.Y + 1;
                if (Math.Abs(cx - DoorX) > 1 || Math.Abs(cy - DoorY) > 1) 
                {
                    if (random.Next(0, 100) < 30)
                        Chests.Add(new Chest(cx, cy));
                }
            }
        }

        private void CreateRoom(Room r)
        {
            for (int y = r.Y; y < r.Y + r.H; y++)
            {
                for (int x = r.X; x < r.X + r.W; x++)
                {
                    map[x, y] = '.';
                }
            }
        }

        private void ConnectRooms(Room r1, Room r2)
        {
            int x = r1.Center.X;
            int y = r1.Center.Y;

            while (x != r2.Center.X)
            {
                map[x, y] = '.';
                x += (r2.Center.X > x) ? 1 : -1;
            }

            while (y != r2.Center.Y)
            {
                map[x, y] = '.';
                y += (r2.Center.Y > y) ? 1 : -1;
            }
        }

        public bool IsWall(int x, int y)
        {
            if (x < 0 || x >= Width || y < 0 || y >= Height) return true;
            return map[x, y] == '#';
        }

        public char GetTile(int x, int y)
        {
            if (x < 0 || x >= Width || y < 0 || y >= Height) return ' ';
            return map[x, y];
        }
    }

    struct Point
    {
        public int X, Y;
    }

    class Room
    {
        public int X, Y, W, H;
        public Point Center => new Point { X = X + W / 2, Y = Y + H / 2 };

        public bool Intersects(Room other)
        {
            return (X <= other.X + other.W && X + W >= other.X &&
                    Y <= other.Y + other.H && Y + H >= other.Y);
        }
    }
}
