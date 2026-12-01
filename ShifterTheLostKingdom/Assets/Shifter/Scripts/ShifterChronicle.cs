namespace ShifterGame
{
    // The place, the witness and the material clue connect one episode to the next.
    public sealed class ShifterChronicle
    {
        public readonly string Place, Heading, Scene, Speaker, Testimony, EndTitle, EndText;
        ShifterChronicle(string place,string heading,string scene,string speaker,string testimony,string endTitle,string endText)
        {
            Place=place; Heading=heading; Scene=scene; Speaker=speaker; Testimony=testimony; EndTitle=endTitle; EndText=endText;
        }
        public static readonly ShifterChronicle[] Chapters = {
            null,
            new ShifterChronicle("South Canal · Third day without water","The Last Ladle",
                "On the third dry morning, the apothecary takes down the copper kettle. A white line marks the empty canal, but the palace fountains still run. A boy with an empty jug leads the five to the south gate. His mother worked here. Last night someone took her name off the duty board.",
                "Atin, apothecary's apprentice","“We caught dew off the eaves. Enough to wet my sister's lips. To brew the medicine, we need a whole cart.”",
                "The First Kettle","Atin fills the kettle. The herbs unfurl. A harbor seal is wedged in the cartwheel. Someone changed a shipping order the night before the water stopped. Its new destination was Mist Harbor."),
            new ShifterChronicle("Western Bay · First ebb tide","A Boat Still at Sea",
                "The seal belongs to a ferry. Empty ropes hang from the quay, and someone is knocking on a hull out in the fog. The pilot bell still keeps time, but its signal tells homebound ships to turn away. The ferry has spent the night beyond the reef.",
                "Mara, harbor pilot","“Forty years I've listened to that bell. Last night it lied to me for the first time. That's my crew out there, knocking.”",
                "A Letter from the Fog","The sailor comes ashore clutching half a star chart. The observatory issued the bell tower's orders. The time on the back of the chart matches the moment the south gate closed."),
            new ShifterChronicle("Calendar Hill · A moonless night","The Missing Star",
                "The chart leads to the Royal Observatory. Its mirrors still follow the stars, but every order they send points to the throne. A young mapmaker opens the logbook. Someone has cut a shape from the page just big enough to hold a crown.",
                "Venn, mapmaker","“I grew up thinking the stars ruled the tides. Then I saw someone change this table. Even the lamps at home went out.”",
                "The Buried Constellation","A maintenance line is etched into the Black Crown. Starlight passes through the negative and throws a map of mine tunnels onto the wall. For the first time, Venn signs a chart without asking the Crown."),
            new ShifterChronicle("Eastern Mine Ridge · End of the night shift","The Late Shift Bell",
                "The line leads to the kingdom's deepest foundry. Miners hang brass tags by the lift and take them home at the bell. A whole row still hangs there. The throne has drawn the heat from the lift. Below, the knocks grow fainter.",
                "Soda, pit forewoman","“The tag with the worn corner is my father's. He says the old hands go last. Three short knocks means it's him.”",
                "The Night Shift Returns","The lift catches the rack again. The crew reaches for the last headlamp, then sends the spare heat to the glasshouse beyond the ridge. Roots have already split the copper return pipe."),
            new ShifterChronicle("Royal Nursery · Rain under glass","Seeds Remember",
                "Rain falls inside the glass dome under a clear sky. The Crown grafted the refugees' food crops onto one vine to draw power from their growth. A gardener has sewn the last few free seedlings into her coat. The levy patrol will have to get past her first.",
                "Ruta, seed keeper","“My grandmother saved this one. The pods come up purple. While someone remembers that, someone will come back to plant it.”",
                "Beyond the Roots","Water reaches the seedbeds. Ruta splits a hollow root and draws out a salt-stained debt note. The glasshouse, the mines and the river all appear on one contract. The original lies below the tide."),
            new ShifterChronicle("Inner Bay Vaults · Second ebb tide","Who Borrowed the River?",
                "The tide drops three feet, exposing a lintel unseen for years. The tax rolls say the residents freely gave their water, heat and crops to the throne. Another ledger lies at the back of a cabinet. Every thumbprint on its pages came from the same hand.",
                "Nera, archivist","“I was nineteen that year. I laid every wet page out to dry. I know which ledger is real. I remember why I kept quiet, too.”",
                "The Names in the Ledger","The seal fades. The original contract shows seven circuits, each with its own shutoff. Nera carries the ledger into the dawn. She will tell the people herself why she stayed silent."),
            new ShifterChronicle("Royal High Court · Just before sunrise","The Empty Throne",
                "No monarch sits here. The Black Crown has turned generations of obedience into an order that still runs. Miners, sailors and gardeners gather outside the court. They want to know who gets to turn the tap for tomorrow's first bucket.",
                "Iris","“This chair has been waiting for someone else to sit in it. Today we brought the keys for the people outside.”",
                "Morning in Seven Cities","The last order falls silent. Atin turns the apothecary tap. The harbor bell follows a sailor's hand. In the nursery a purple bean splits its shell. Beside the Black Crown in the archive lies a blank page for whoever wants to sign next.")
        };
    }
}
