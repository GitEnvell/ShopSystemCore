namespace ShopSystemWeb
{
    public class DiscrepancyAct
    {
        public int Id { get; set; }
        public string ActNumber { get; set; }
        public string Reason { get; set; }
        public DateTime CreationDate { get; set; }
        public bool? IsConfirmed { get; set; }

        // Связь с поставкой и товаром
        public int SupplyId { get; set; }
        public int ProductId { get; set; }
        public int ExpectedQuantity { get; set; }  // по накладной
        public int ActualQuantity { get; set; }    // по факту

        public DiscrepancyAct(string actNumber, string reason, int supplyId, int productId, int expectedQuantity, int actualQuantity)
        {
            if (string.IsNullOrWhiteSpace(actNumber))
                throw new ArgumentException("Номер акта не может быть пустым");
            if (string.IsNullOrWhiteSpace(reason))
                throw new ArgumentException("Причина не может быть пустой");
            if (supplyId <= 0)
                throw new ArgumentException("Поставка должна быть указана");
            if (productId <= 0)
                throw new ArgumentException("Товар должен быть указан");
            if (expectedQuantity < 0 || actualQuantity < 0)
                throw new ArgumentException("Количество не может быть отрицательным");

            ActNumber = actNumber;
            Reason = reason;
            SupplyId = supplyId;
            ProductId = productId;
            ExpectedQuantity = expectedQuantity;
            ActualQuantity = actualQuantity;
            CreationDate = DateTime.Now;
            IsConfirmed = null; // ожидает подтверждения
        }

        public void Confirm() => IsConfirmed = true;
        public void Reject() => IsConfirmed = false;
    }
}