using System.Runtime.CompilerServices;

// The parts of the game loop are internal, because nobody outside should use them. The tests may.
[assembly: InternalsVisibleTo("Billiards.Tests.Game")]
