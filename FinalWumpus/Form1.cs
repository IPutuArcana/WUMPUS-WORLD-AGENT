using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace FinalWumpus
{
    public partial class Form1 : Form
    {
        private const int GridSize = 6;
        private const int NumPits = 5;

        private Button[,] gridButtons = new Button[GridSize, GridSize];
        private Random rand = new Random();

        private Point wumpusPos, goldPos;
        private List<Point> pits = new List<Point>();
        private bool wumpusAlive = true;

        private int agentX, agentY;
        private bool hasArrow = true, hasGold = false, isDead = false;

        private bool[,] isVisited = new bool[GridSize, GridSize];
        private bool[,] hasBreeze = new bool[GridSize, GridSize];
        private bool[,] hasStench = new bool[GridSize, GridSize];

        private int[,] stenchScore = new int[GridSize, GridSize];
        private int[,] breezeScore = new int[GridSize, GridSize];

        private Stack<Point> pathHistory = new Stack<Point>();
        private Label lblSensor, lblAction;

        public Form1()
        {
            InitializeComponent();
            InitializeGrid();
            GenerateWorld();
        }

        private void GenerateWorld()
        {
            pits.Clear(); pathHistory.Clear();
            List<Point> occupied = new List<Point>();
            agentX = rand.Next(GridSize); agentY = rand.Next(GridSize);
            occupied.Add(new Point(agentX, agentY));
            wumpusPos = GetRandomEmptyPos(occupied); occupied.Add(wumpusPos);
            goldPos = GetRandomEmptyPos(occupied); occupied.Add(goldPos);
            for (int i = 0; i < NumPits; i++) { Point p = GetRandomEmptyPos(occupied); pits.Add(p); occupied.Add(p); }

            wumpusAlive = true; hasArrow = true; hasGold = false; isDead = false;
            for (int y = 0; y < GridSize; y++)
                for (int x = 0; x < GridSize; x++)
                {
                    isVisited[x, y] = false; hasBreeze[x, y] = false; hasStench[x, y] = false;
                    stenchScore[x, y] = 0; breezeScore[x, y] = 0;
                }

            AnalyzeMemory(); UpdateUI();
        }

        private void AnalyzeMemory()
        {
            // SENSING: Catat sensor di kotak saat ini
            bool cb = pits.Exists(p => IsAdjacent(agentX, agentY, p.X, p.Y));
            bool cs = wumpusAlive && IsAdjacent(agentX, agentY, wumpusPos.X, wumpusPos.Y);
            hasBreeze[agentX, agentY] = cb;
            hasStench[agentX, agentY] = cs;
            isVisited[agentX, agentY] = true;

            // DEDUKSI: Hitung ulang seluruh peta berdasarkan riwayat kunjungan
            for (int y = 0; y < GridSize; y++) for (int x = 0; x < GridSize; x++) { stenchScore[x, y] = 0; breezeScore[x, y] = 0; }
            for (int y = 0; y < GridSize; y++) for (int x = 0; x < GridSize; x++)
            {
                if (isVisited[x, y])
                {
                    foreach (Point p in GetAdjacentCells(x, y))
                    {
                        if (hasStench[x, y]) stenchScore[p.X, p.Y]++;
                        if (hasBreeze[x, y]) breezeScore[p.X, p.Y]++;
                    }
                }
            }
            lblSensor.Text = $"Sensor: {(cb ? "[Breeze]" : "")} {(cs ? "[Stench]" : "")}";
        }

        private void BtnStep_Click(object sender, EventArgs e)
        {
            if (isDead || hasGold) return;
            if (agentX == goldPos.X && agentY == goldPos.Y) { hasGold = true; lblAction.Text = "Menang!"; UpdateUI(); return; }

            // PRIORITAS 1: TEMBAK (Triangulasi bukti >= 2)
            foreach (Point p in GetAdjacentCells(agentX, agentY))
            {
                if (hasArrow && stenchScore[p.X, p.Y] >= 2)
                {
                    hasArrow = false;
                    lblAction.Text = $"Tembak Wumpus di ({p.X},{p.Y})";
                    if (p.X == wumpusPos.X && p.Y == wumpusPos.Y) wumpusAlive = false;
                    UpdateUI(); return;
                }
            }

            // PRIORITAS 2: NAVIGASI
            Point? nextMove = null;
            foreach (Point p in GetAdjacentCells(agentX, agentY))
                if (stenchScore[p.X, p.Y] == 0 && breezeScore[p.X, p.Y] == 0) nextMove = p;

            if (nextMove != null) { pathHistory.Push(new Point(agentX, agentY)); agentX = nextMove.Value.X; agentY = nextMove.Value.Y; }
            else if (pathHistory.Count > 0) { Point p = pathHistory.Pop(); agentX = p.X; agentY = p.Y; }

            if (pits.Contains(new Point(agentX, agentY)) || (wumpusAlive && agentX == wumpusPos.X && agentY == wumpusPos.Y)) isDead = true;
            AnalyzeMemory(); UpdateUI();
        }

        private void UpdateUI()
        {
            for (int y = 0; y < GridSize; y++) for (int x = 0; x < GridSize; x++)
            {
                gridButtons[x, y].Text = isVisited[x, y] ? "V" : "!?";
                gridButtons[x, y].BackColor = Color.LightGray;
                if (stenchScore[x, y] >= 2 && wumpusAlive) { gridButtons[x, y].Text = "WMP!"; gridButtons[x, y].BackColor = Color.Red; }
                else if (breezeScore[x, y] >= 2) { gridButtons[x, y].Text = "PIT!"; gridButtons[x, y].BackColor = Color.DarkGray; }
                else if (isVisited[x, y] && stenchScore[x, y] == 0 && breezeScore[x, y] == 0) gridButtons[x, y].BackColor = Color.LightCyan;
            }
            gridButtons[agentX, agentY].Text = "AGEN"; gridButtons[agentX, agentY].BackColor = Color.LightGreen;
        }

        private void InitializeGrid()
        {
            this.Text = "Wumpus World AI - Master Tactician";
            int buttonSize = 80;
            this.Size = new Size((GridSize * buttonSize) + 60, (GridSize * buttonSize) + 160);
            for (int y = 0; y < GridSize; y++) for (int x = 0; x < GridSize; x++)
            {
                Button btn = new Button { Size = new Size(buttonSize, buttonSize), Location = new Point(20 + (x * buttonSize), 20 + ((GridSize - 1 - y) * buttonSize)), Enabled = false };
                gridButtons[x, y] = btn; this.Controls.Add(btn);
            }
            Button btnStep = new Button { Text = "Next AI Step", Size = new Size(100, 40), Location = new Point(20, (GridSize * buttonSize) + 30) };
            btnStep.Click += BtnStep_Click; this.Controls.Add(btnStep);
            lblSensor = new Label { Location = new Point(130, (GridSize * buttonSize) + 30), Size = new Size(200, 20), BackColor = Color.LightYellow };
            this.Controls.Add(lblSensor);
            lblAction = new Label { Location = new Point(130, (GridSize * buttonSize) + 50), Size = new Size(200, 20), BackColor = Color.White };
            this.Controls.Add(lblAction);
        }

        private bool IsAdjacent(int x1, int y1, int x2, int y2) => (Math.Abs(x1 - x2) == 1 && y1 == y2) || (Math.Abs(y1 - y2) == 1 && x1 == x2);
        private List<Point> GetAdjacentCells(int x, int y) { var l = new List<Point>(); if (x > 0) l.Add(new Point(x - 1, y)); if (x < GridSize - 1) l.Add(new Point(x + 1, y)); if (y > 0) l.Add(new Point(x, y - 1)); if (y < GridSize - 1) l.Add(new Point(x, y + 1)); return l; }
        private Point GetRandomEmptyPos(List<Point> occupied) { Point p; do { p = new Point(rand.Next(GridSize), rand.Next(GridSize)); } while (occupied.Contains(p)); return p; }
        private void BtnRestart_Click(object sender, EventArgs e) => GenerateWorld();
    }
}