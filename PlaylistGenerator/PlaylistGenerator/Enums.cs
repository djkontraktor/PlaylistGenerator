namespace PlaylistGenerator
{
    public enum TokenKind
    {
        Word,
        LeftParen,
        RightParen,
        End,
    }

    public enum CustomTagName
    {
        STARRATING,
        PRODUCER,
    }

    public enum BooleanOperator
    {
        And,
        Or
    }

    public enum TagType
    {
        Title,
        Album,
        Artist,
        AlbumArtist,
        Genre,
        Comment,
        Grouping,
        Date,
        Year,
        StarRating,
        Tempo,
        Bpm,
        TrackNumber,
        DiscNumber,
        Producer,
    }

}
