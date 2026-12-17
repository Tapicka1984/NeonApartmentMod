namespace NeonApartmentMod
{
    public static class Texts
    {
        public const string PhoneGuyName = "Guy on the Phone";
        public const string ZoeyName = "Zoey";
        public const string BuildingName = "Halcyon Tower";

        public static readonly string[] OverheardCall =
        {
            "No, Ma, I'm not okay! Six years in that place and they toss me out like yesterday's noodles!",
            "Because the landlord found out I was renting out my couch, that's why. 'Breach of lease.' Whatever.",
            "Yeah, 4B. They already slapped a 'for rent' sign on the door. {price} up front, can you believe that?",
            "Halcyon Tower, Ma. The one with the busted blue sign, right here in the district. You've been there a hundred times.",
            "...I don't know where I'm sleeping tonight. I'll call you back."
        };

        public const string AfterCallThought =
            "A whole apartment, just sitting there empty... Halcyon Tower, the one with the busted blue sign. Might be worth a look.";

        public const string MissionName = "A Place of My Own";
        public const string MissionDescription =
            "Zoey overheard a guy on the phone complaining that he got kicked out of apartment 4B in Halcyon Tower. " +
            "The place is up for rent. Somewhere in the Residential District there's a building with a busted blue sign...";
        public const string TaskFind = "Find Halcyon Tower (look for the busted blue sign)";
        public const string TaskRent = "Rent apartment 4B ({price})";

        public const string FoundNotice = "<b><color=#5CC8FF>You found the flat!</color></b> Halcyon Tower, apartment 4B.";
        public const string ApartmentBanner = "<b><color=#FFE7B8>Halcyon Tower</color></b>, apartment 4B. Home.";
        public const string DoorLocked = "Halcyon Tower. Residents only.";
        public static readonly string[] RentSign =
        {
            "@Thought:A sign is taped to the intercom: \"UNIT 4B AVAILABLE. Furnished. {price}, first payment up front. Pay at the terminal.\"",
            "@Thought:Furnished, working shower, my own bed... and no more crashing wherever I can."
        };
        public const string ChoiceRent = "Pay {price} and rent apartment 4B";
        public const string ChoiceLater = "Not right now";
        public const string NotEnoughMoney = "@Thought:The terminal beeps angrily. Not enough credits. I'll have to come back with {price}.";
        public const string Rented = "@Thought:The terminal chirps and spits out a keycard. Apartment 4B, Halcyon Tower... mine.";

        public const string ApartmentMissing = "The keycard beeps, but the door stays shut. Movers are still hauling the old tenant's junk out... I'll come back later. (Neon Apartment Mod: run get_sprites.bat in the mod folder first.)";
        public const string SleepQuestion = "Go to sleep until morning?";
        public const string SleepYes = "Sleep";
        public const string SleepNo = "Not yet";
        public const string WokeUp = "Home sweet home. Time to face Neon City again.";
    }
}
