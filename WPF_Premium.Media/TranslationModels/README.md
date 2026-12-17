# Offline translation models

This application uses Bergamot Translator through BergamotTranslatorSharp and Mozilla's compact CPU translation models. English translates directly to Vietnamese. Chinese translates through English and then Vietnamese. Translation runs locally.

The English-to-Vietnamese and Chinese-to-English model files were downloaded from Mozilla's Firefox Translations model registry. They are distributed under the Mozilla Public License 2.0; see `MPL-2.0.txt`. BergamotTranslatorSharp is a separate MPL-2.0 library distributed through NuGet.
