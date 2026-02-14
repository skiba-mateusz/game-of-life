using System.Text;

var lines = new List<string>()
{
    "Lk...s.",
    ".S..L..",
    ".l...a.",
    "....l..",
    ".L.k.aK",
};

var animalFactory = new AnimalFactory();
var interpreter = new BoardInterpreter(animalFactory);
var board = interpreter.Parse(lines);
var actions = new List<IGameAction>()
{
    new MovementAction(),
    new HuntingAction(),
    new ReproductionAction(animalFactory)
};
var game = new GameOfLife(board, actions);
game.SimulateGame(10);

public interface IDisplayable
{
    string Display();
}

public interface IMovable
{
    List<Position> GetPossibleMoves(Position position);
}

public interface IPredator
{
    bool CanHunt(IAnimal prey);
    bool TryHunt(IAnimal prey);
}

public interface IReproducible
{
    bool TryReproduce(IAnimal partner);
    bool CanReproduce(IAnimal partner);
}

public interface IAnimal : IDisplayable, IMovable, IReproducible
{
    Gender Gender { get; }
    char Symbol { get; }
    AnimalSpecies Species { get; }
}

public interface IAnimalFactory
{
    IAnimal Create(Gender gender, AnimalSpecies species);
}

public interface IBoardInterpreter
{
    IBoard Parse(List<string> lines);
}

public interface IBoard : IDisplayable
{
    List<Position> GetAdjacentPositions(Position position);
    IEnumerable<Tuple<Position, IAnimal>> GetAnimalsInOrder();   
    IAnimal? GetAnimalAtPosition(Position position);
    bool TryMoveAnimal(IAnimal animal, Position from, Position to);
    bool TryPlaceAnimal(IAnimal animal, Position position);
    bool TryRemoveAnimal(Position position);
}

public interface IGameAction
{
    void Execute(IBoard board);
}

public interface IGameOfLife
{   
    void NextTurn();
    void SimulateGame(int turns);
}

public record struct Position(int X, int Y);

public enum AnimalSpecies
{
    Antelope,
    Lion,
    Elephant,
    Crocodile,
}

public enum Gender
{
    Male,
    Female
}

public class GameOfLife : IGameOfLife
{
    private readonly IBoard _board;
    private readonly IList<IGameAction> _actions;

    public GameOfLife(IBoard board, List<IGameAction> actions)
    {
        _board = board ?? throw new ArgumentNullException(nameof(board));
        _actions = actions.ToList() ?? throw new ArgumentNullException(nameof(actions));
    }

    public void NextTurn()
    {
        foreach (var action in _actions)
        {
            action.Execute(_board);
        }
        Console.WriteLine(_board.Display());
    }

    public void SimulateGame(int turns)
    {
        Console.WriteLine(_board.Display());
        for (var i = 0; i < turns; i++)
        {
            NextTurn();
        }
    }
}

public class MovementAction : IGameAction
{
    public void Execute(IBoard board)
    {
        foreach (var (position, animal) in board.GetAnimalsInOrder().ToList())
        {
            var moves = animal.GetPossibleMoves(position);
            foreach (var move in moves)
            {
                if (board.TryMoveAnimal(animal, position, move))
                {
                    break;
                }
            }
        }
    }
}

public class HuntingAction : IGameAction
{
    public void Execute(IBoard board)
    {
        foreach (var (position, animal) in board.GetAnimalsInOrder().ToList())
        {
            if (animal is not IPredator predator)
            {
                continue;
            }
            
            var adjacentPositions = board.GetAdjacentPositions(position);
            foreach (var adjacentPosition in adjacentPositions)
            {
                var prey = board.GetAnimalAtPosition(adjacentPosition);
                if (prey == null)
                {
                    continue;
                }
                
                if (predator.TryHunt(prey))
                {
                    board.TryRemoveAnimal(adjacentPosition);
                    break;
                }
            }
        }
    }
}

public class ReproductionAction : IGameAction
{
    private readonly IAnimalFactory _animalFactory;
    private readonly Random _random = new Random();
    
    public ReproductionAction(IAnimalFactory animalFactory)
    {
        _animalFactory = animalFactory ?? throw new ArgumentNullException(nameof(animalFactory));
    }
    
    public void Execute(IBoard board)
    {
        var alreadyReproducedAnimals = new HashSet<IAnimal>();
        var newborns = new HashSet<IAnimal>();
        
        foreach (var (position, animal) in board.GetAnimalsInOrder().ToList())
        {
            if (alreadyReproducedAnimals.Contains(animal))
            {
                continue;
            }
            
            var adjacentPositions = board.GetAdjacentPositions(position);
            foreach (var adjacentPosition in adjacentPositions)
            {
                var partner = board.GetAnimalAtPosition(adjacentPosition);
                if (partner == null || newborns.Contains(partner))
                {
                    continue;
                }

                if (alreadyReproducedAnimals.Contains(partner))
                {
                    continue;
                }

                if (animal.TryReproduce(partner))
                {
                    alreadyReproducedAnimals.Add(animal);
                    alreadyReproducedAnimals.Add(partner);
                    
                    var genders = new List<Gender> { Gender.Male, Gender.Female };
                    var baby = _animalFactory.Create(genders[_random.Next(0, 2)], animal.Species);
                    var motherPosition = animal.Gender == Gender.Female ? position : adjacentPosition;

                    var possibleBabyPositions = new List<Position>
                    {
                        motherPosition with { X = motherPosition.X - 1 },
                        motherPosition with { X = motherPosition.X + 1 },
                        motherPosition with { Y = motherPosition.Y - 1 },
                        motherPosition with { Y = motherPosition.Y + 1 },
                    };

                    foreach (var possibleBabyPosition in possibleBabyPositions)
                    {
                        if (board.TryPlaceAnimal(baby, possibleBabyPosition))
                        {
                            newborns.Add(baby);
                            break;
                        }
                    }
                }
            }
        }
    }
}

public class BoardInterpreter : IBoardInterpreter
{
    private readonly IAnimalFactory _animalFactory;

    public BoardInterpreter(IAnimalFactory animalFactory)
    {
        _animalFactory = animalFactory ?? throw new ArgumentNullException(nameof(animalFactory));
    }

    public IBoard Parse(List<string> lines)
    {
        if (lines == null || lines.Count == 0)
        {
            throw new ArgumentException("lines can't be null or empty");
        }
        
        var rows = lines.Count;
        var cols = lines.Max(l => l.Length);

        var board = new Board(rows, cols);

        for (var row = 0; row < rows; row++)
        {
            for (var col = 0; col < cols; col++)
            {
                var symbol = col < lines[row].Length ? lines[row][col] : '.';
                if (symbol == '.')
                {
                    continue;
                }

                var animal = CreateAnimalFromSymbol(symbol);
                board.TryPlaceAnimal(animal, new Position(row, col));
            }
        }
        return board;
    }

    private IAnimal CreateAnimalFromSymbol(char symbol)
    {
        return symbol switch
        {
            'a' => _animalFactory.Create(Gender.Female, AnimalSpecies.Antelope),
            'A' => _animalFactory.Create(Gender.Male, AnimalSpecies.Antelope),
            'l' => _animalFactory.Create(Gender.Female, AnimalSpecies.Lion),
            'L' => _animalFactory.Create(Gender.Male, AnimalSpecies.Lion),
            'k' => _animalFactory.Create(Gender.Female, AnimalSpecies.Crocodile),
            'K' => _animalFactory.Create(Gender.Male, AnimalSpecies.Crocodile),
            's' => _animalFactory.Create(Gender.Female, AnimalSpecies.Elephant),
            'S' => _animalFactory.Create(Gender.Male, AnimalSpecies.Elephant),
            _ => throw new ArgumentException($"Invalid symbol {symbol}")
        };
    }
}

public class Board : IBoard
{
    public int Rows { get; }
    public int Columns { get; }
    private readonly IAnimal?[,] _board;

    public Board(int rows, int columns)
    {
        if (rows <= 0)
        {
            throw new ArgumentException("rows can't be less than 1");
        }
        if (columns <= 0)
        {
            throw new ArgumentException("columns can't be less than 1");
        }
        
        Rows = rows;
        Columns = columns;
        _board = new IAnimal?[rows, columns];
    }

    public string Display()
    {
        var builder = new StringBuilder();

        for (var i = 0; i < Rows; i++)
        {
            for (var j = 0; j < Columns; j++)
            {
                var animal = _board[i, j];
                if (animal == null)
                {
                    builder.Append('.');
                    continue;
                }
                
                builder.Append(animal.Display());
            }
            builder.AppendLine();
        }
        
        return builder.ToString();
    }

    public bool TryPlaceAnimal(IAnimal animal, Position position)
    {
        if (!IsValidPosition(position) || IsOccupied(position))
        {
            return false;
        }
        _board[position.X, position.Y] = animal;
        return true;
    }

    public IAnimal? GetAnimalAtPosition(Position position)
    {
        return !IsValidPosition(position) ? null : _board[position.X, position.Y];
    }

    public bool TryRemoveAnimal(Position position)
    {
        if (!IsValidPosition(position))
        {
            return false;
        }
        _board[position.X, position.Y] = null;
        return true;
    }

    public bool TryMoveAnimal(IAnimal animal, Position from, Position to)
    {
        if (!IsValidPosition(from) || !IsValidPosition(to) || IsOccupied(to))
        {
            return false;
        }

        _board[from.X, from.Y] = null;
        _board[to.X, to.Y] = animal;
        return true;
    }
    
    public List<Position> GetAdjacentPositions(Position position)
    {
        var directions = new List<Position>()
        {
            position with { X = position.X - 1 },
            position with { X = position.X + 1 },
            position with { Y = position.Y - 1 },
            position with { Y = position.Y + 1 },
        };
        return directions.Where(IsValidPosition).ToList();
    }

    public IEnumerable<Tuple<Position, IAnimal>> GetAnimalsInOrder()
    {
        for (var row = 0; row < Rows; row++)
        {
            for (var col = 0; col < Columns; col++)
            {
                var animal = _board[row, col];
                if (animal != null)
                {
                    yield return new Tuple<Position, IAnimal>(new Position(row, col), animal);
                } 
            }
        }
    }
    
    private bool IsValidPosition(Position position)
    {
        return position.X >= 0 &&
               position.X < Rows &&
               position.Y >= 0 &&
               position.Y < Columns;
    }

    private bool IsOccupied(Position position)
    {
        return _board[position.X, position.Y] != null;
    }
}

public abstract class Animal : IAnimal
{
    public Gender Gender { get; }
    public abstract char Symbol { get; }
    public abstract AnimalSpecies Species { get; }

    protected Animal(Gender gender)
    {
        Gender = gender;
    }

    public string Display() => Symbol.ToString();
    
    public bool TryReproduce(IAnimal partner)
    {
        return CanReproduce(partner);
    }

    public bool CanReproduce(IAnimal partner)
    {
        return partner.Species == Species && partner.Gender != Gender;
    }
    
    public abstract List<Position> GetPossibleMoves(Position position);
}

public abstract class Predator : Animal, IPredator
{
    protected Predator(Gender gender) : base(gender) {}

    public bool TryHunt(IAnimal prey)
    {
        return CanHunt(prey);
    }
    
    public abstract bool CanHunt(IAnimal prey);
}

public class Antelope : Animal
{
    public override AnimalSpecies Species => AnimalSpecies.Antelope;
    public override char Symbol => Gender == Gender.Male ? 'A' : 'a';

    public Antelope(Gender gender) : base(gender) {}

    public override List<Position> GetPossibleMoves(Position position)
    {
        return new List<Position>() { position with { Y = position.Y + 1} };
    }
}

public class Lion : Predator
{
    public override AnimalSpecies Species => AnimalSpecies.Lion;
    public override char Symbol => Gender == Gender.Male ? 'L' : 'l';

    public Lion(Gender gender) : base(gender) {}

    public override List<Position> GetPossibleMoves(Position position)
    {
        return new List<Position>() { position with { Y = position.Y + 1 }, position with { Y = position.Y - 1} };
    }
    
    public override bool CanHunt(IAnimal prey)
    {
        return prey is Antelope;
    }
}

public class Crocodile : Predator
{
    public override AnimalSpecies Species => AnimalSpecies.Crocodile;
    public override char Symbol => Gender == Gender.Male ? 'K' : 'k';

    public Crocodile(Gender gender) : base(gender) {}

    public override List<Position> GetPossibleMoves(Position position)
    {
        return new List<Position>()
        { 
            position with { X = position.X - 1 },
            position with { X = position.X + 1}, 
        };
    }
    public override bool CanHunt(IAnimal prey)
    {
        return prey is Antelope;
    }
}

public class Elephant : Animal
{
    public override AnimalSpecies Species => AnimalSpecies.Elephant;
    public override char Symbol => Gender == Gender.Male ? 'S' : 's';

    public Elephant(Gender gender) : base(gender) {}

    public override List<Position> GetPossibleMoves(Position position)
    {
        return new List<Position>()
            { 
                position with { X = position.X - 1 },
                position with { Y = position.Y + 1}, 
                position with { X = position.X + 1 },
                position with { Y = position.Y - 1 },
            };
    }
}

public class AnimalFactory : IAnimalFactory
{
    public IAnimal Create(Gender gender, AnimalSpecies species)
    {
        return species switch
        {
            AnimalSpecies.Antelope => new Antelope(gender),
            AnimalSpecies.Lion => new Lion(gender),
            AnimalSpecies.Crocodile => new Crocodile(gender),
            AnimalSpecies.Elephant => new Elephant(gender),
            _ => throw new ArgumentException($"Unknown animal type {species}")
        };
    }
}