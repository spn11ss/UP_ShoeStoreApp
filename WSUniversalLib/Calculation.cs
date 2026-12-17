using System;

namespace WSUniversalLib
{
    public class Calculation
    {
        /// <summary>
        /// Рассчитывает целое количество условных единиц товара для закупки с учетом скидки,
        /// коэффициента категории и процента страхового запаса (потерь при логистике) поставщика.
        /// </summary>
        /// <param name="categoryId">Идентификатор категории товара (1 или 2).</param>
        /// <param name="supplierId">Идентификатор поставщика (1 или 2).</param>
        /// <param name="count">Количество необходимого товара для заказа (> 0).</param>
        /// <param name="price">Базовая цена товара (> 0).</param>
        /// <param name="discount">Действующая скидка в процентах (от 0 до 100).</param>
        /// <returns>Целое количество условных единиц (округленное вверх) или -1 при некорректных данных.</returns>
        public int GetQuantityForOrder(int categoryId, int supplierId, int count, float price, float discount)
        {
            
            if (count <= 0 || price <= 0 || discount < 0 || discount >= 100)
            {
                return -1;
            }

            
            double categoryCoefficient;
            switch (categoryId)
            {
                case 1:
                    categoryCoefficient = 2.3;
                    break;
                case 2:
                    categoryCoefficient = 4.5;
                    break;
                default:
                    return -1;
            }

            
            double lossPercent;
            switch (supplierId)
            {
                case 1:
                    lossPercent = 0.001;
                    break;
                case 2:
                    lossPercent = 0.005; 
                    break;
                default:
                    return -1;
            }

 
            double baseVolume = count * (price * (1.0 - discount / 100.0)) * categoryCoefficient;


            double totalVolume = baseVolume / (1.0 - lossPercent);

            return (int)Math.Ceiling(totalVolume);
        }
    }
}
