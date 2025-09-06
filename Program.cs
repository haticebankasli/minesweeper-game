using System;
using System.IO;
using SFML.Graphics;
using SFML.Window;
using SFML.System;
using System.Collections.Generic;
using System.Threading;

public class Game
{
    private bool isMine;
    public bool IsRevealed { get; set; }
    public bool IsFlagged { get; set; }
    public int NeighboringMines { get; set; }
    //initializes the cell setting weather it contains a mine
    public Game(bool isMine)
    {
        this.isMine = isMine;
        IsRevealed = false;
        IsFlagged = false;
        NeighboringMines = 0;
    }
    //return if the cell contains a mine
    public bool GetIsMine() => isMine;
    //sets if the cell contains a mine
    public void SetIsMine(bool isMine) => this.isMine = isMine;
}

public class Field
{
    //manges the minesweeper grid and game logic
    private List<List<Game>> cells;
    private int size;
    private float cellSize;
    private bool gameOver;
    public int FlaggedMines { get; private set; }
    private int totalMines;
    private Texture gameOverTexture;
    private Sprite gameOverSprite;
    private Texture winTexture;
    private Sprite winSprite;
    private Font font;
    private int elapsedTime;
    private int bestTime;
    public int ElapsedTime => elapsedTime;
    public int BestTime => bestTime;
    private string bestTimeFilePath = "best_time.txt";
    public bool GameWon { get; private set; }
    private int moveCount;
    //initializes the grid ,placing mines,and setting up resources
    public Field(int size, int totalMines, float cellSize)
    {
        this.size = size;
        this.totalMines = totalMines;
        this.cellSize = cellSize;
        this.moveCount = 0;
        cells = new List<List<Game>>();
        gameOver = false;
        FlaggedMines = 0;
        GameWon = false;
        font = new Font("arial.ttf");
        bestTime = LoadBestTime();
        //load game over texture and sprite
        gameOverTexture = new Texture("lost.png");
        gameOverSprite = new Sprite(gameOverTexture)
        {
            Position = new Vector2f((size * cellSize - gameOverTexture.Size.X) / 2, ((size * cellSize + 40) - gameOverTexture.Size.Y) / 2)
        };
        //load win texture and sprite
        winTexture = new Texture("win.png");
        winSprite = new Sprite(winTexture)
        {
            Position = new Vector2f((size * cellSize - winTexture.Size.X) / 2, ((size * cellSize + 40) - winTexture.Size.Y) / 2)
        };
        //initialize the grid with empty cells
        for (int i = 0; i < size; i++)
        {
            List<Game> row = new List<Game>();
            for (int j = 0; j < size; j++)
            {
                row.Add(new Game(false));
            }
            cells.Add(row);
        }
    }
    //randomly places mines on the grid
    public void PlaceMines()
    {
        Random random = new Random();

        for (int i = 0; i < totalMines; i++)
        {
            int x, y;
            do
            {
                x = random.Next(size);
                y = random.Next(size);
            } while (cells[y][x].GetIsMine());

            cells[y][x].SetIsMine(true);
        }
    }
    //checks if the game is over
    public bool IsGameOver() => gameOver;
    //counts mines in the neighboars cells around a given cell
    private int CountNeighboringMines(int x, int y)
    {
        int mineCount = 0;
        for (int i = -1; i <= 1; i++)
        {
            for (int j = -1; j <= 1; j++)
            {
                if (i == 0 && j == 0) continue;//skip the current cell
                int newX = x + j;
                int newY = y + i;
                if (newX >= 0 && newX < size && newY >= 0 && newY < size && cells[newY][newX].GetIsMine())
                {
                    mineCount++;
                }
            }
        }
        return mineCount;
    }
    //draw the grid and elements
    public void Draw(RenderWindow window, string playerName, float cellSize)
    {
        //draw the timer and game info
        RectangleShape timerArea = new RectangleShape(new Vector2f(size * cellSize, 40));
        timerArea.FillColor = new Color(211, 211, 211);
        timerArea.Position = new SFML.System.Vector2f(0, 0);
        window.Draw(timerArea);

        Text timerText = new Text($"Time: {elapsedTime}s", font, 24);
        timerText.Position = new SFML.System.Vector2f(10, 5);
        timerText.FillColor = Color.Black;
        window.Draw(timerText);

        Text bestTimeText = new Text($"Best Time: {bestTime}s", font, 24);
        bestTimeText.Position = new SFML.System.Vector2f(150, 5);
        bestTimeText.FillColor = Color.Black;
        window.Draw(bestTimeText);

        Text developerInfo = new Text("DEV: Hatice Bankasli", font, 20)
        {
            Position = new Vector2f(10, window.Size.Y - 25),
            FillColor = Color.Black
        };
        window.Draw(developerInfo);

        Text playerInfo = new Text($"Player: {playerName}", font, 20)
        {
            Position = new Vector2f(500, 5),
            FillColor = Color.Black
        };
        window.Draw(playerInfo);

        Text moveCountText = new Text($"Moves: {moveCount}", font, 24);
        moveCountText.Position = new Vector2f(350, 5);
        moveCountText.FillColor = Color.Black;
        window.Draw(moveCountText);
        //draw the grid cells
        for (int i = 0; i < cells.Count; i++)
        {
            for (int j = 0; j < cells[i].Count; j++)
            {
                RectangleShape cellShape = new RectangleShape(new Vector2f(cellSize, cellSize));
                //determines the cell appearance based on its state
                if (cells[i][j].IsRevealed)
                {
                    cellShape.FillColor = cells[i][j].GetIsMine() ? Color.Red : Color.White;
                }
                else if (cells[i][j].IsFlagged)
                {
                    cellShape.FillColor = Color.Green;
                }
                else
                {
                    cellShape.FillColor = new Color(200, 200, 200);
                }
                // add a black outline around the cell
                cellShape.OutlineColor = Color.Black;
                cellShape.OutlineThickness = 1;
                cellShape.Position = new Vector2f(j * cellSize, i * cellSize + 40);
                window.Draw(cellShape);
                //display the number of neighboars mines for revealed cells
                if (cells[i][j].IsRevealed && !cells[i][j].GetIsMine() && cells[i][j].NeighboringMines > 0)
                {
                    Text numberText = new Text(cells[i][j].NeighboringMines.ToString(), font, 24)
                    {
                        Position = new Vector2f(j * cellSize + 10, i * cellSize + 45),
                        FillColor = Color.Black
                    };
                    window.Draw(numberText);
                }
            }
        }
        //show the game over or win images if appropriate
        if (gameOver && !GameWon)
        {
            RevealAllMines();
            window.Draw(gameOverSprite);
            return;
        }

        if (FlaggedMines == totalMines && !gameOver)
        {
            GameWon = true;
            if (elapsedTime < bestTime || bestTime == 0)
            {
                bestTime = elapsedTime;
                SaveBestTime(bestTime);
            }
            window.Draw(winSprite);
        }
    }
    //reveals all mines when the game ends
    public void RevealAllMines()
    {
        for (int i = 0; i < size; i++)
        {
            for (int j = 0; j < size; j++)
            {
                if (cells[i][j].GetIsMine())
                {
                    cells[i][j].IsRevealed = true;
                }
            }
        }
    }
    // if the game didnt ends the timer increases
    public void UpdateTimer()
    {
        if (!gameOver && !GameWon)
        {
            elapsedTime++;
        }
    }

    public void RevealCell(int x, int y, bool isFirstClick = false)
    {
        if (x >= 0 && x < size && y >= 0 && y < size && !cells[y][x].IsFlagged)
        {
            if (!cells[y][x].IsRevealed)
            {

                if (isFirstClick)
                {
                    moveCount++;
                }

                cells[y][x].IsRevealed = true;

                if (cells[y][x].GetIsMine())
                {
                    gameOver = true;
                    RevealAllMines();
                    return;
                }

                int neighborMines = CountNeighboringMines(x, y);
                cells[y][x].NeighboringMines = neighborMines;

                if (neighborMines == 0)
                {
                    for (int i = -1; i <= 1; i++)
                    {
                        for (int j = -1; j <= 1; j++)
                        {
                            if (i == 0 && j == 0) continue;
                            RevealCell(x + j, y + i);
                        }
                    }
                }
            }
        }
    }
    // place or remove flag
    public void ToggleFlag(int x, int y)
    {
        if (x >= 0 && x < size && y >= 0 && y < size && !cells[y][x].IsRevealed)
        {
            cells[y][x].IsFlagged = !cells[y][x].IsFlagged;
            FlaggedMines += cells[y][x].IsFlagged ? 1 : -1;
            moveCount++;
        }
    }
    // load best time from the file
    private int LoadBestTime()
    {
        if (File.Exists(bestTimeFilePath))
        {
            int.TryParse(File.ReadAllText(bestTimeFilePath), out bestTime);
        }
        return bestTime;
    }

    private void SaveBestTime(int time)
    {
        File.WriteAllText(bestTimeFilePath, time.ToString());
    }
}
public class Scoreboard
{
    private string playerName;
    private int elapsedTime;
    private int bestTime;
    private Font font;
    private List<(string name, int time)> topScores;
    private string scoreFilePath = "scores.txt";

    public Scoreboard(string playerName, int elapsedTime, int bestTime, bool isWinner)
    {
        this.playerName = playerName;
        this.elapsedTime = elapsedTime;
        this.bestTime = bestTime;
        font = new Font("arial.ttf");
        topScores = new List<(string, int)>();

        LoadTopScores();
        if (isWinner)
        {
            UpdateTopScores();
        }

        SaveTopScores();
    }

    private void LoadTopScores()
    {
        if (File.Exists(scoreFilePath))
        {
            foreach (var line in File.ReadAllLines(scoreFilePath))
            {
                var parts = line.Split(' ');
                if (parts.Length == 2 && int.TryParse(parts[1], out int time))
                {
                    topScores.Add((parts[0], time));
                }
            }
        }

        topScores.Sort((a, b) => a.time.CompareTo(b.time));
        if (topScores.Count > 5)
        {
            topScores = topScores.GetRange(0, 5);
        }
    }

    private void UpdateTopScores()
    {

        topScores.RemoveAll(score => score.name == playerName);

        topScores.Add((playerName, elapsedTime));

        topScores.Sort((a, b) => a.time.CompareTo(b.time));
        if (topScores.Count > 5)
        {
            topScores = topScores.GetRange(0, 5);
        }
    }

    private void SaveTopScores()
    {
        using (StreamWriter writer = new StreamWriter(scoreFilePath))
        {
            foreach (var score in topScores)
            {
                writer.WriteLine($"{score.name} {score.time}");
            }
        }
    }

    public void Show()
    {
        RenderWindow scoreboardWindow = new RenderWindow(new VideoMode(400, 300), "Top 5 Players");
        scoreboardWindow.SetFramerateLimit(60);

        while (scoreboardWindow.IsOpen)
        {
            scoreboardWindow.DispatchEvents();
            scoreboardWindow.Clear(Color.White);

            Text titleText = new Text("Top 5 Players", font, 24)
            {
                Position = new Vector2f(100, 20),
                FillColor = Color.Black
            };
            scoreboardWindow.Draw(titleText);

            for (int i = 0; i < topScores.Count; i++)
            {
                var score = topScores[i];
                Text scoreText = new Text($"{i + 1}. {score.name}: {score.time}s", font, 20)
                {
                    Position = new Vector2f(50, 60 + i * 40),
                    FillColor = Color.Black
                };
                scoreboardWindow.Draw(scoreText);
            }

            scoreboardWindow.Display();
            if (Mouse.IsButtonPressed(Mouse.Button.Left))
            {
                scoreboardWindow.Close();
            }
        }
    }
}

class Program
{
    static void Main(string[] args)
    {
        Console.WriteLine("Enter your name:");
        string playerName = Console.ReadLine();

        int size = -1;
        int totalMines = -1;

        while (size < 10 || size > 30)
        {
            Console.WriteLine("Enter a grid size between 10 and 30: ");
            size = int.Parse(Console.ReadLine());
        }

        while (totalMines < 10 || totalMines > size * size)
        {
            Console.WriteLine($"Enter a number of mines between 10 and {size * size}: ");
            totalMines = int.Parse(Console.ReadLine());
        }

        uint maxWindowWidth = 800;
        uint maxWindowHeight = 800;
        float cellSize = Math.Min(maxWindowWidth / size, (maxWindowHeight - 100) / size);
        uint windowWidth = (uint)(size * cellSize);
        uint windowHeight = (uint)(size * cellSize + 100);

        RenderWindow window = new RenderWindow(new VideoMode(windowWidth, windowHeight), "Minesweeper");
        window.SetFramerateLimit(60);

        Field field = new Field(size, totalMines, cellSize);
        field.PlaceMines();

        Clock clock = new Clock();
        Clock updateClock = new Clock();

        while (window.IsOpen)
        {
            window.DispatchEvents();

            if (updateClock.ElapsedTime.AsSeconds() >= 1)
            {
                field.UpdateTimer();
                updateClock.Restart();
            }

            window.Clear(Color.White);
            field.Draw(window, playerName, cellSize);
            window.Display();

            if (field.IsGameOver())
            {
                field.RevealAllMines();
                Thread.Sleep(3000);
                window.Close();
            }

            if (field.GameWon)
            {
                Thread.Sleep(3000);
                window.Close();
            }

            if (clock.ElapsedTime.AsSeconds() > 0.1f)
            {
                var mousePosition = Mouse.GetPosition(window);

                if (Mouse.IsButtonPressed(Mouse.Button.Left))
                {
                    int x = (int)(mousePosition.X / cellSize);
                    int y = (int)((mousePosition.Y - 40) / cellSize);
                    field.RevealCell(x, y, true);
                }

                if (Mouse.IsButtonPressed(Mouse.Button.Right))
                {
                    int x = (int)(mousePosition.X / cellSize);
                    int y = (int)((mousePosition.Y - 40) / cellSize);
                    field.ToggleFlag(x, y);
                }

                clock.Restart();
            }
        }

        if (field.GameWon)
        {
            Scoreboard scoreboard = new Scoreboard(playerName, field.ElapsedTime, field.BestTime, true);
            scoreboard.Show();
        }
        else
        {
            Scoreboard scoreboard = new Scoreboard(playerName, field.ElapsedTime, field.BestTime, false);
            scoreboard.Show();
        }


    }

}