// Bilingual (BG/EN) UI strings. Both dictionaries must keep identical key
// sets (enforced by test/i18n.test.ts). Default language is Bulgarian; the
// toggle persists in localStorage and sets document.documentElement.lang.
export type Lang = 'bg' | 'en';

export const LANGS: readonly Lang[] = ['bg', 'en'];
export const DEFAULT_LANG: Lang = 'bg';
export const LANG_STORAGE_KEY = 'hexbg-lang';

const bg: Record<string, string> = {
    appTitle: 'HexBG',
    tagline: 'България, община по община, от публични данни',
    navMap: 'Карта',
    navAbout: 'Относно',
    langToggleLabel: 'Език',
    searchPlaceholder: 'Търсене на населено място, община или област…',
    searchNoResults: 'Няма съвпадения',
    resultSettlement: 'населено място',
    resultMunicipality: 'община',
    resultDistrict: 'област',
    wholeCountry: 'Цяла страна',
    countryName: 'България',
    population2025Label: 'Население (2025)',
    peopleUnit: 'души',
    areaLabel: 'Площ',
    km2Unit: 'км²',
    densityLabel: 'Гъстота на населението',
    medianLabel: 'медиана',
    extremesHeading: 'Крайности',
    extremesAmong: 'Сред {0} с данни',
    highestLabel: 'Най-високи',
    lowestLabel: 'Най-ниски',
    mapHint: 'Докоснете шестоъгълник или община на картата, или потърсете по име.',
    lensSelectLabel: 'Слой',
    menuLabel: 'Меню',
    groupPopulation: 'Население',
    groupEconomy: 'Икономика',
    groupCensus2021: 'Преброяване 2021',
    groupElections: 'Избори',
    groupOther: 'Други',
    levelAuto: 'Авто',
    dataAttribution: 'Данни',
    geometryAttribution: 'Геометрия',
    reliefAttribution: 'Релеф',
    provenance: 'Произход',
    close: 'Затвори',
    legendNoData: 'Няма данни',
    yearLabel: 'Година',
    levelHex: 'Шестоъгълници',
    levelAdm1: 'Области',
    levelAdm2: 'Общини',
    levelSettlement: 'Населени места',
    allSourcesHeading: 'Всички източници',
    lensSourcesHeading: 'Източници на слоя',
    geometryHeading: 'Геометрия и ЕКАТТЕ гръбнак',
    sourceLabel: 'Източник',
    urlLabel: 'URL',
    downloadedLabel: 'Изтеглен на',
    sizeLabel: 'Размер',
    shaLabel: 'SHA-256',
    aboutHeading: 'Относно HexBG',
    aboutSourcesLicences: 'Източници и лицензи',
    aboutMethodology: 'Методология',
    aboutKnownLimitations: 'Известни ограничения',
    licenceNsi: 'НСИ — NSI Licence v2.0',
    licenceGrao: 'ГРАО — информация от публичния сектор под ЗДОИ',
    licenceCik: 'ЦИК — отворени данни под Директива 2019/1024',
    licenceAz: 'Агенция по заетостта — информация от публичния сектор под ЗДОИ',
    licenceCorine: 'CORINE Land Cover 2024 (c) Европейска комисия / ЕЕА',
    licenceGb: 'geoBoundaries — CC BY 4.0',
    licenceOsm: 'OpenStreetMap — ODbL',
    limitationCache:
        'Откриването на промени в кешираните изтегляния разчита на валидаторите, които сървърът връща в отговор на HEAD заявка (Content-Length, Last-Modified, ETag); всички изпратени валидатори трябва да съвпадат с кеша. Източник, който публикува отново съдържание с идентичен размер без никакви валидатори, се изтегля повторно (безопасната посока), никога не се преизползва тихомълком.',
    credits:
        'Идеята за шестоъгълната мозайка идва от usaciv на Andrej Karpathy; дизайнът на статистическите слоеве следва Hexpaña на Jose Fresco Benaim; HexBG е независима реализация за България, разработена с Mistral Large 4. Лиценз: MIT.',
    errorLoadData: 'Неуспешно зареждане на данните.',
    mapLoading: 'Зареждане на картата…',
    emptyStateHint:
        'Картата е празна, защото още не е избран слой с данни. Изберете показател — население, икономика или избори — и тя ще се оцвети. След това докоснете шестоъгълник, община или населено място, за да видите стойността му.',
    emptyStateCta: 'Изберете слой',
    pickLensHint: 'Изберете слой от менюто горе, за да видите стойности на картата.',
    wrongLevelHint: 'Този слой няма данни на това ниво — сменете мащаба или слоя.'
};

const en: Record<string, string> = {
    appTitle: 'HexBG',
    tagline: 'Bulgaria, municipality by municipality, from public data',
    navMap: 'Map',
    navAbout: 'About',
    langToggleLabel: 'Language',
    searchPlaceholder: 'Search a settlement, municipality or district…',
    searchNoResults: 'No matches',
    resultSettlement: 'settlement',
    resultMunicipality: 'municipality',
    resultDistrict: 'district',
    wholeCountry: 'Whole country',
    countryName: 'Bulgaria',
    population2025Label: 'Population (2025)',
    peopleUnit: 'people',
    areaLabel: 'Area',
    km2Unit: 'km²',
    densityLabel: 'Population density',
    medianLabel: 'median',
    extremesHeading: 'Extremes',
    extremesAmong: 'Among {0} with data',
    highestLabel: 'Highest',
    lowestLabel: 'Lowest',
    mapHint: 'Tap a hexagon or municipality on the map, or search by name.',
    lensSelectLabel: 'Lens',
    menuLabel: 'Menu',
    groupPopulation: 'Population',
    groupEconomy: 'Economy',
    groupCensus2021: 'Census 2021',
    groupElections: 'Elections',
    groupOther: 'Other',
    levelAuto: 'Auto',
    dataAttribution: 'Data',
    geometryAttribution: 'Geometry',
    reliefAttribution: 'Relief',
    provenance: 'Provenance',
    close: 'Close',
    legendNoData: 'No data',
    yearLabel: 'Year',
    levelHex: 'Hexagons',
    levelAdm1: 'Districts',
    levelAdm2: 'Municipalities',
    levelSettlement: 'Settlements',
    allSourcesHeading: 'All sources',
    lensSourcesHeading: 'Lens sources',
    geometryHeading: 'Geometry and the ЕКАТТЕ spine',
    sourceLabel: 'Source',
    urlLabel: 'URL',
    downloadedLabel: 'Downloaded',
    sizeLabel: 'Size',
    shaLabel: 'SHA-256',
    aboutHeading: 'About HexBG',
    aboutSourcesLicences: 'Sources and licences',
    aboutMethodology: 'Methodology',
    aboutKnownLimitations: 'Known limitations',
    licenceNsi: 'NSI — NSI Licence v2.0',
    licenceGrao: 'GRAO — public sector information under ЗДОИ',
    licenceCik: 'CEC — open data under Directive 2019/1024',
    licenceAz: 'Employment Agency — public sector information under ЗДОИ',
    licenceCorine: 'CORINE Land Cover 2024 (c) European Commission / EEA',
    licenceGb: 'geoBoundaries — CC BY 4.0',
    licenceOsm: 'OpenStreetMap — ODbL',
    limitationCache:
        'Change detection for cached downloads relies on the validators a server returns to a HEAD request (Content-Length, Last-Modified, ETag); all sent validators must agree with the cache. A source that republishes identical-size content without any validators is redownloaded (the safe direction), never silently reused.',
    credits:
        "the hex-mosaic idea comes from Andrej Karpathy's usaciv; the statistical-lens design follows Jose Fresco Benaim's Hexpaña; HexBG is an independent implementation for Bulgaria, developed with Mistral Large 4. Licence: MIT.",
    errorLoadData: 'Failed to load data.',
    mapLoading: 'Loading map…',
    emptyStateHint:
        'The map is empty because no data lens is selected yet. Pick an indicator — population, economy or elections — and it will light up. Then tap a hexagon, municipality or settlement to see its value.',
    emptyStateCta: 'Pick a lens',
    pickLensHint: 'Pick a lens from the menu above to see values on the map.',
    wrongLevelHint: 'This lens has no data at this level — change the zoom or the lens.'
};

export const dictionaries: Record<Lang, Record<string, string>> = { bg, en };

export function t(lang: Lang, key: string): string {
    return dictionaries[lang][key] ?? key;
}

// About page paragraphs. The EN text describes the lens set shipped on main
// (issue #34); the BG text is a faithful mirror translation preserving the
// credit sentence and the EU-hosting phrase.
export const about: Record<Lang, string[]> = {
    en: [
        'HexBG is an interactive, bilingual (Bulgarian/English) map for exploring Bulgaria from public data: hex-level population from the GRAO register (15.09.2026) as the opening lens, settlement population, population density, change 2015-2025 and the 65+ share (NSI, 2025), registered unemployment (2025), GDP per capita by region (2024), how the country voted in the 2026 election rounds, and ten Census 2021 lenses at district level in their own "Census 2021" group. Four levels, reached by zooming: 1,085 equal-area hexagons 12.5 km across; 28 districts; 265 municipalities; 5,257 settlements; and election sections inside cities. Every number is computed by a reproducible pipeline. Every download is recorded with its URL, date and SHA-256. Every lens shows its source, its year and its download date.',
        'Sources and licences: НСИ under NSI Licence v2.0; ГРАО as public sector information under ЗДОИ; ЦИК as open data under Directive 2019/1024; Employment Agency as public sector information; geoBoundaries under CC BY 4.0; OpenStreetMap under ODbL. Upcoming: a land-cover lens from CORINE Land Cover 2024 (c) European Commission / EEA, pending its source download (issue #7).',
        'Methodology: ЕКАТТЕ is the join spine across all sources. One vintage per lens, labelled. Missing data is null, never zero. Hex values are sums of point-referenced statistics and raster cells, not areal estimates; administrative statistics are shown at their own level. Each lens has a reconciliation test: national totals must match the official figures exactly or the build fails.',
        "Credits: the idea of drawing a country as a hex mosaic from public data comes from Andrej Karpathy's usaciv. The statistical-lens design follows Jose Fresco Benaim's Hexpaña. HexBG is an independent implementation for Bulgaria, developed with Mistral Large 4 and hosted in the EU by Codeberg. MIT licence. DOI: [placeholder].",
        'HexBG is developed and published by Kalatech (kalatech.net).',
        'Known limitations: hex values aggregate point statistics and raster cells; a settlement with approximate coordinates lands in the nearest matching hex. Years differ per lens and are labelled on each lens; the Census 2021 lenses (group "Census 2021", year 2021) are shown at district level, never smeared onto hexes. Unemployment is published by municipality and GDP by region; those lenses do not pretend to be finer. Election sections without usable coordinates are excluded from city views and counted.'
    ],
    bg: [
        'HexBG е интерактивна двуезична (български/английски) карта за изследване на България от публични данни: население по шестоъгълници от регистъра на ГРАО (15.09.2026) като начален слой, население по населени места, гъстота на населението, промяна 2015-2025 и дял на 65+ (НСИ, 2025), регистрирана безработица (2025), БВП на глава от населението по региони (2024), как е гласувастраната на изборите през 2026 г., и десет слоя от Преброяване 2021 на областно ниво в собствена група "Преброяване 2021". Четири нива, до коити се стига при промяна на мащтаба: 1 085 равновелики шестоъгълники с размер 12,5 км; 28 области; 265 общини; 5 257 населени места; и секции за гласуване в градовете. Всеки брой се изчислява от въпроизводим pipeline. Всяко изтегляне се записва с URL, дата и SHA-256. Всеки слой показва свояизточник, своята година и датата си на изтегляне.',
        'Източници и лицензи: НСИ под NSI Licence v2.0; ГРАО като информация от публичния сектор под ЗДОИ; ЦИК като отворени данни под Директива 2019/1024; Агенцията по заетостта като информация от публичния сектор; geoBoundaries под CC BY 4.0; OpenStreetMap под ODbL. Предстоящо: слой за земно покритие от CORINE Land Cover 2024 (c) Европейска комисия / ЕЕА, очакващ изтеглянето на източника си (issue #7).',
        'Методология: ЕКАТТЕ е гръбнакът за свързване на всички източници. Една версия на данните на слой, обозначен с годината си. Липсващите данни са null, никога нула. Стойностите на шестоъгълниците са суми от точково отнесени статистики и растерни клетки, а не площни оценки; административната статистика се показва на собственото си ниво. Всеки слой има тест за сверяване: националните общи стойности трябва да съвпадат точно с официалните данни, иначе изграждането се проваля.',
        'Заслуги: идеята да се рисува страна като мозайка от шестоъгълници от публични данни идва от usaciv на Andrej Karpathy. Дизайнът на статистическите слоеве следва Hexpaña на Jose Fresco Benaim. HexBG е независима реализация за България, разработена с Mistral Large 4 и хостната в ЕС от Codeberg. Лиценз MIT. DOI: [placeholder].',
        'HexBG се разработва и публикува от Kalatech (kalatech.net).',
        'Известни ограничения: стойностите на шестоъгълниците агрегират точкови статистики и растерни клетки; населено място с приблизителни координати попада в най-близкия съвпадащ шестоъгълник. Годините са различни за отделните слоеве и са обозначени на всеки слой; слоевете от Преброяване 2021 (група „Преброяване 2021“, 2021 г.) се показват на областно ниво, никога не се размазват на шестоъгълниците. Безработицата се публикува по общини, а БВП — по региони; тези слоеве не претендират да са по-фини. Секциите за гласуване без използваеми координати са изключени от градските изгледи и са преброени.'
    ]
};
