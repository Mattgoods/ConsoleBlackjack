// Yo quick review:
//
// 1. Naming: a few methods are lowercase or typo’d (ex: getHand, PLayerHit). 
//    Just bump those to PascalCase or Async suffix for consistency.
// 
// 2. Main method is carrying a lot and might feel cleaner to break out 
//    player turn, dealer turn, and check winner into helpers.
//
// 3. Mixing console I/O with game logic makes it a little harder to test. 
//    If you split the game engine from the console printing you could reuse this later 
//    in a different app like with a GUI or something.
//
// 4. The for loop that deals the initial hand is a little weird with the i++ inside. 
//    Might be more readable to just deal explicitly (player gets 1, dealer gets 1, repeat).
//
// 5. A couple of unused `using`s at the top. Not a big deal but easy cleanup.
// 
// 6. Overall: extremely solid start, it works, and the ASCII cards are a fun touch. Good work fellas.


using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using System.Text.Json;
// using System.Diagnostics; // prob can yank this, not used
// using System.Runtime.CompilerServices; // same here
using System.Collections.Generic;
using System.Linq;

class Program
{
    static async Task Main(string[] args)
    {
        using HttpClient client = new();
        client.DefaultRequestHeaders.Accept.Clear();
        client.DefaultRequestHeaders.Accept.Add(
            new MediaTypeWithQualityHeaderValue("application/json"));
        client.DefaultRequestHeaders.Add("User-Agent", "BlackjackApp");

        Console.WriteLine("Welcome to the Blackjack!");

        var deck = await GetShuffledDeckAsync(client);
        Console.WriteLine($"Playing with Deck ID: {deck.deck_id}");

        BlackJack game = new BlackJack(deck.deck_id, client);

        Console.WriteLine("Your input options are: Stop to end game, H to hit, and S to stand\n");

        string input = "";

        while (input != "Stop")
        {
            game.gameReset(); // style nit: GameReset()

            var hand = await game.getHand(client, deck.deck_id); // style nit: GetHandAsync()

            int playerVal = game.playerHandValue;
            int dealerVal = game.dealerHandValue;

            // player’s turn loop
            while (playerVal < 21)
            {
                input = Console.ReadLine();

                if (input == "H")
                {
                    playerVal = await game.PLayerHit(client, deck.deck_id); // typo: PLayerHit → PlayerHitAsync

                    if (playerVal > 21)
                    {
                        // could print "you busted" here, instead of silent break
                        break;
                    }
                }
                else if (input == "S")
                {
                    // dealer logic kinda lives here inline, could move to a helper like PlayDealerTurn()
                    while (dealerVal <= 16)
                    {
                        Console.WriteLine("Dealer drawing...");
                        dealerVal = await game.DealerHit(client, deck.deck_id);
                        if (dealerVal > 21) break;
                    }

                    // tiny style thing: LINQ would simplify this
                    // var codes = game.dealerCards.Select(c => c.code).ToList();
                    List<string> codes = new List<string>();
                    foreach (Card c in game.dealerCards)
                    {
                        codes.Add(c.code);
                    }
                    game.PrintAsciiCards(codes);
                    break;
                }
                else
                {
                    // maybe a quick Console.WriteLine("Invalid input, try H/S/Stop") would be nice
                }
            }

            // outcome logic
            // feels like all these checks could live in one “EvaluateRound(playerVal, dealerVal)” helper
            if (playerVal == 21 && dealerVal != 21)
                Console.WriteLine("BlackJack! You win!");
            else if ((playerVal > dealerVal && playerVal < 21) || dealerVal > 21)
                Console.WriteLine("You win!\nDealer had: " + game.dealerHandValue);
            else if (playerVal == dealerVal)
                Console.WriteLine("Tie.");
            else if (dealerVal <= 21)
                Console.WriteLine("You lost!\nDealer had: " + game.dealerHandValue);

            // UX idea: instead of “Stop” keyword, maybe ask “Play again? (y/n)” so players don’t have to remember the magic word.
        }
    }

    static async Task<DeckResponse> GetShuffledDeckAsync(HttpClient client)
    {
        // API URL is hardcoded here, could move to a const at top of file
        string url = "https://www.deckofcardsapi.com/api/deck/new/shuffle/?deck_count=6";
        var response = await client.GetAsync(url);
        var responseStream = await response.Content.ReadAsStreamAsync();
        var deck = await JsonSerializer.DeserializeAsync<DeckResponse>(responseStream);
        // would be good to null-check deck before returning
        return deck;
    }

    static async Task<DrawHand> DrawCardsAsync(HttpClient client, string deckId, int count)
    {
        string url = $"https://www.deckofcardsapi.com/api/deck/{deckId}/draw/?count={count}";
        var response = await client.GetAsync(url);
        response.EnsureSuccessStatusCode(); // nice, keeps it safe
        var responseStream = await response.Content.ReadAsStreamAsync();
        var draw = await JsonSerializer.DeserializeAsync<DrawHand>(responseStream);
        return draw!; // non-null assert that could crash if API changes, maybe guard instead
    }

    public class DeckResponse
    {
        // C# convention is PascalCase props but leaving them lower matches the API JSON.
        // If you want both, you can do [JsonPropertyName("deck_id")] public string DeckId { get; set; }
        public bool success { get; set; }
        public string deck_id { get; set; }
        public bool shuffled { get; set; }
        public int remaining { get; set; }
    }

    public class DrawHand
    {
        public bool success { get; set; }
        public string deck_id { get; set; }
        public List<Card> cards { get; set; }
        public int remaining { get; set; }
    }

    public class Card
    {
        public string code { get; set; }
        public string image { get; set; }
        public string value { get; set; }
        public string suit { get; set; }

        // could add helper methods here like int GetNumericValue() so HandValue switch is simpler
    }

    public class BlackJack
    {
        public string deck_id;
        public int playerHandValue;
        public int dealerHandValue;

        public List<Card> playerCards = new List<Card>();
        public List<Card> dealerCards = new List<Card>();

        HttpClient Client;

        public BlackJack(string deckId, HttpClient client)
        {
            this.deck_id = deckId;
            this.Client = client;
        }

        public async Task<DrawHand> getHand(HttpClient client, string deckId)
        {
            var hand = await DrawCardsAsync(client, deckId, 4);
            Console.WriteLine("Starting new Hand...\n");

            // the i++ inside the loop makes it harder to follow
            // easier to just deal explicitly:
            // playerCards.Add(hand.cards[0]);
            // dealerCards.Add(hand.cards[1]);
            // playerCards.Add(hand.cards[2]);
            // dealerCards.Add(hand.cards[3]);
            for (int i = 0; i < 4; i++)
            {
                playerCards.Add(hand.cards.ElementAt(i));
                i++;
                dealerCards.Add(hand.cards.ElementAt(i));
            }

            playerHandValue = HandValue(playerCards);

            var codes = new List<string> { playerCards[0].code, playerCards[1].code };
            game.PrintAsciiCards(codes); // draws player’s hand
            Console.WriteLine("You drew a: " + playerHandValue);

            dealerHandValue = HandValue(dealerCards);

            codes = new List<string> { "DOWN", dealerCards[1].code };
            PrintAsciiCards(codes);
            Console.WriteLine("Dealer drew a: " + dealerCards[1].value);

            return hand;
        }

        public async Task<int> PLayerHit(HttpClient client, string deckId)
        {
            var hand = await DrawCardsAsync(client, deckId, 1);
            playerCards.Add(hand.cards[0]);
            playerHandValue = HandValue(playerCards);

            var codes = playerCards.Select(c => c.code).ToList();
            PrintAsciiCards(codes);
            Console.WriteLine("You have: " + playerHandValue);

            return playerHandValue;
        }

        public async Task<int> DealerHit(HttpClient client, string deckId)
        {
            var hand = await DrawCardsAsync(client, deckId, 1);
            dealerCards.Add(hand.cards[0]);
            dealerHandValue = HandValue(dealerCards);

            var codes = dealerCards.Select(c => c.code).ToList();
            PrintAsciiCards(codes);
            Console.WriteLine("Dealer has: " + dealerHandValue);

            return dealerHandValue;
        }

        public void gameReset()
        {
            // could just do Clear() on existing lists instead of new ones
            playerHandValue = 0;
            dealerHandValue = 0;
            playerCards = new List<Card>();
            dealerCards = new List<Card>();
        }

        private int HandValue(List<Card> hand)
        {
            int total = 0;
            int aceCount = 0;

            foreach (var card in hand)
            {
                // would be nice to push this into Card itself (like card.GetValue())
                switch (card.value)
                {
                    case "KING":
                    case "QUEEN":
                    case "JACK":
                        total += 10;
                        break;
                    case "ACE":
                        total += 11;
                        aceCount++;
                        break;
                    default:
                        total += int.Parse(card.value);
                        break;
                }
            }

            // ace adjustment works well, nice touch
            while (total > 21 && aceCount > 0)
            {
                total -= 10;
                aceCount--;
            }
            return total;
        }

        public void PrintAsciiCards(List<string> cards)
        {
            // nice ASCII art, could separate this out into its own “CardPrinter” class for modularity
            var asciiCards = cards.Select(GetCardAscii).ToList();
            for (int line = 0; line < 7; line++)
            {
                foreach (var cardLines in asciiCards)
                {
                    Console.Write(cardLines[line] + "  ");
                }
                Console.WriteLine();
            }
        }

        private static string[] GetCardAscii(string card)
        {
            if (card == "DOWN")
            {
                // face-down card
                return new[]
                {
                    "+-------+",
                    "|///////|",
                    "|///////|",
                    "|///////|",
                    "|///////|",
                    "|///////|",
                    "+-------+"
                };
            }
            else
            {
                // card parsing logic works fine here
                string value, suitSymbol;

                if (card.Length == 3) // e.g. "10H"
                {
                    value = "10";
                    suitSymbol = GetSuitSymbol(card[2]);
                }
                else
                {
                    value = card[0].ToString();
                    suitSymbol = GetSuitSymbol(card[1]);
                }

                string valLeft = value.PadRight(2);
                string valRight = value.PadLeft(2);

                return new[]
                {
                    "+-------+",
                    $"|{valLeft}     |",
                    "|       |",
                    $"|   {suitSymbol}   |",
                    "|       |",
                    $"|     {valRight}|",
                    "+-------+"
                };
            }
        }

        private static string GetSuitSymbol(char suit)
        {
            // could make this return ♥ ♦ ♣ ♠ instead of H/D/C/S for flair
            return suit switch
            {
                'H' => "H",
                'D' => "D",
                'C' => "C",
                'S' => "S",
                _ => "?"
            };
        }
    }
}
