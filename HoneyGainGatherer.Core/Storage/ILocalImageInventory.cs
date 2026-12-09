using System.Collections.Generic;

namespace HoneyGainGatherer.Core.Storage
{
    /// <summary>
    /// Lists and removes the image versions that are stored on the device.
    /// </summary>
    public interface ILocalImageInventory
    {
        /// <summary>
        /// Lists the stored image versions, ordered from the newest to the oldest.
        /// </summary>
        /// <returns>The stored image versions.</returns>
        IEnumerable<LocalImage> GetAll();

        /// <summary>
        /// Resolves the image that the device would run.
        /// </summary>
        /// <returns>The effective image, or <c>null</c> when no image is stored.</returns>
        LocalImage? GetEffectiveImage();

        /// <summary>
        /// Removes every stored image version except the one with the given label.
        /// </summary>
        /// <param name="label">The label of the image version to keep.</param>
        /// <returns>The number of image versions that were removed.</returns>
        int RetainOnly(string label);

        /// <summary>
        /// Removes an image version and everything that it extracted.
        /// </summary>
        /// <param name="label">The label of the image to remove.</param>
        /// <returns><c>true</c> when the image was removed; otherwise, <c>false</c>.</returns>
        bool Remove(string label);
    }
}