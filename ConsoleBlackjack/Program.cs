using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using System.Text.Json;
using System.Collections.Specialized;
using System.Diagnostics;
using System.Runtime.CompilerServices;

class Program
{
    static async Task Main(string[] args)
    {
        using HttpClient client = new();
        client.DefaultRequestHeaders.Accept.Clear();
        client.DefaultRequestHeaders.Accept.Add(
            new MediaTypeWithQualityHeaderValue("application/json"));
        client.DefaultRequestHeaders.Add("User-Agent", "BlackjackApp");

        //await GetShuffledDeckAsync(client);

        Console.WriteLine("Welcome to the Blackjack!");

        var deck = await GetShuffledDeckAsync(client);
        Console.WriteLine($"Playing with Deck ID: {deck.deck_id}");

        BlackJack game = new BlackJack(deck.deck_id, client);

        Console.WriteLine("Your input options are: Stop to end game, H to hit, and S to stand\n");

        string input = "";

        while(input != "Stop")
        {

            game.gameReset();

            await Task.Delay(1000);
            Console.WriteLine();

            var hand = await game.getHand(client, deck.deck_id);

            int playerVal = game.playerHandValue;
            int dealerVal = game.dealerHandValue;

            while (playerVal < 21)
            {

                input = Console.ReadLine();

                if(input == "H")
                {
                    playerVal = await game.PLayerHit(client, deck.deck_id);

                    if (playerVal > 21)
                    {
                        //Console.WriteLine("You Lost!");
                        break;
                    }
                }
                else if(input == "S")
                {
                    while(dealerVal <= 16)
                    {
                        Console.WriteLine("Dealer drawing...");

                        dealerVal = await game.DealerHit(client, deck.deck_id);

                        if (dealerVal > 21)
                        {
                            //Console.WriteLine("You win!");
                            //Console.WriteLine("Dealer had: " + game.dealerHandValue);
                            break;
                        }
                    }
                    List<string> codes = new List<string>();
                    foreach(Card c in game.dealerCards)
                    {
                        codes.Add(c.code);
                    }

                    game.PrintAsciiCards(codes);

                    break;
                }
            }
            if(playerVal == 21 && dealerVal != 21)
            {
                Console.WriteLine("BlackJack! You win!");
            }
            else if ((playerVal > dealerVal && playerVal < 21) || dealerVal > 21)
            {
                Console.WriteLine("You win!");
                Console.WriteLine("Dealer had: " + game.dealerHandValue);
            }
            else if (playerVal == dealerVal)
            {
                Console.WriteLine("Tie.");
            }
            else if(dealerVal <= 21)
            {
                Console.WriteLine("You lost!");
                Console.WriteLine("Dealer had: " + game.dealerHandValue);
            }
        }
    }

    static async Task<DeckResponse> GetShuffledDeckAsync(HttpClient client)
    {
        string url = "https://www.deckofcardsapi.com/api/deck/new/shuffle/?deck_count=6";

        HttpResponseMessage response = await client.GetAsync(url);

        // Deserialize JSON response
        var responseStream = await response.Content.ReadAsStreamAsync();
        var deck = await JsonSerializer.DeserializeAsync<DeckResponse>(responseStream);
        return deck;
    }

    static async Task<DrawHand> DrawCardsAsync(HttpClient client, string deckId, int count)
    {
        string url = $"https://www.deckofcardsapi.com/api/deck/{deckId}/draw/?count={count}";

        HttpResponseMessage response = await client.GetAsync(url);

        response.EnsureSuccessStatusCode();

        var responseStream = await response.Content.ReadAsStreamAsync();
        var draw = await JsonSerializer.DeserializeAsync<DrawHand>(responseStream);
        return draw!;
    }

    public class DeckResponse
    {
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

            for(int i = 0; i < 4; i++)
            {
                playerCards.Add(hand.cards.ElementAt(i));
                i++;
                dealerCards.Add(hand.cards.ElementAt(i));
            }

            playerHandValue = HandValue(playerCards);

            List<string> codes = new List<string> { playerCards.ElementAt(0).code, 
            playerCards.ElementAt(1).code};

            PrintAsciiCards(codes);

            Console.WriteLine("You drew a: " + playerHandValue);

            dealerHandValue = HandValue(dealerCards);

            codes = new List<string> { "DOWN", dealerCards.ElementAt(1).code };

            PrintAsciiCards(codes);

            Console.WriteLine("Dealer drew a: " + dealerCards.ElementAt(1).value);

            return hand;
        }

        public async Task<int> PLayerHit(HttpClient client, string deckId)
        {
            var hand = await DrawCardsAsync(client, deckId, 1);

            playerCards.Add(hand.cards.ElementAt(0));

            playerHandValue = HandValue(playerCards);

            List<string> codes = new List<string>();
            foreach (Card c in playerCards)
            {
                codes.Add(c.code);
            }
            PrintAsciiCards(codes);

            Console.WriteLine("You have: " + playerHandValue);

            return playerHandValue;

        }

        public async Task<int> DealerHit(HttpClient client, string deckId)
        {
            var hand = await DrawCardsAsync(client, deckId, 1);

            dealerCards.Add(hand.cards.ElementAt(0));

            dealerHandValue = HandValue(dealerCards);

            List<string> codes = new List<string>();
            foreach(Card c in dealerCards)
            {
                codes.Add(c.code);
            }
            PrintAsciiCards(codes);

            Console.WriteLine("Dealer has: " + dealerHandValue);

            return dealerHandValue;

        }

        public void gameReset()
        {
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
            // Adjust for aces if bust
            while (total > 21 && aceCount > 0)
            {
                total -= 10;
                aceCount--;
            }
            return total;
        }

        public void PrintAsciiCards(List<string> cards)
        {
            // Convert each card into its ASCII representation
            List<string[]> asciiCards = new List<string[]>();

            foreach (var card in cards)
            {
                asciiCards.Add(GetCardAscii(card));
            }

            // Each card has 7 lines; print line by line across all cards
            for (int line = 0; line < 7; line++)
            {
                foreach (var cardLines in asciiCards)
                {
                    Console.Write(cardLines[line] + "  "); // Print line of current card + spacing
                }
                Console.WriteLine(); // Move to next row of ASCII
            }
        }

        private static string[] GetCardAscii(string card)
        {
            if (card == "DOWN")
            {
                // Face-down card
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
                // Parse value and suit
                string value, suitSymbol;

                if (card.Length == 3) // e.g., "10H"
                {
                    value = "10";
                    suitSymbol = GetSuitSymbol(card[2]);
                }
                else // e.g., "AH", "9S"
                {
                    value = card[0].ToString();
                    suitSymbol = GetSuitSymbol(card[1]);
                }

                string valLeft = value.PadRight(2); // left aligned
                string valRight = value.PadLeft(2); // right aligned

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
