namespace CuuCung.Data
{
    /// <summary>Vùng tác động của kỹ năng Nộ trên lưới 3x3 phe địch (hoặc phe ta với buff).</summary>
    public enum RageArea
    {
        SingleTarget,   // một mục tiêu
        Column,         // cả cột dọc
        Row,            // cả hàng ngang
        Cross,          // chữ thập +
        BackRowPierce,  // xuyên tới hàng sau
        WholeGrid,      // toàn lưới 3x3
        AllyBuff        // buff toàn phe ta
    }
}
