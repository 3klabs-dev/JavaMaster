/* Small shared helpers for the deck pages. */
(function () {
    'use strict';

    var MAX_TYPE_CHIPS = 2;
    var TYPE_LABELS = {
        'multiple-choice': 'Multiple Choice',
        'true-false': 'True or False',
        'matching': 'Matching Type',
        'fill-blank-code': 'Fill in the Blanks Code',
        'drag-drop-code': 'Drag and Drop Code'
    };
    var COVER_ALTS = [
        'Pixel art picnic scene by a river with a white rabbit at a wooden table',
        'Pixel art seaside view at sunset with a lighthouse and a park bench',
        'Pixel art cozy room with cats and a vintage television playing a cake video',
        'Pixel art storefront of a charming bakery called Evening Cakery',
        'Pixel art snowy winter landscape with pine trees and a mushroom house',
        'Pixel art cozy bedroom overlooking a glowing city at night'
    ];

    function el(tag, cls, text) {
        var node = document.createElement(tag);
        if (cls) node.className = cls;
        if (text !== undefined) node.textContent = text;
        return node;
    }

    window.JMDeck = {
        MAX_TYPE_CHIPS: MAX_TYPE_CHIPS,
        TYPE_LABELS: TYPE_LABELS,
        COVER_ALTS: COVER_ALTS,
        el: el
    };
})();
