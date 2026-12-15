using System;
using System.Collections.Generic;
using Shares.Domain.Entities;

namespace Shares.Domain
{
    public static class Constants
    {
        /// <summary>
        /// List of tickers used for daily performance tracking and fundamental analysis 
        /// including Earnings Per Share (EPS) and Book Value Per Share (BVPS) ratios.
        /// </summary>
        public static readonly List<string> CurrentPerformanceTickers =
        [
            "4GLD.DE",
            "SGBS.MI",
            "XAD6.DE",
            "3GOL.MI",
            "3SIL.MI",
            "VUSD.L",
            "VUSD.L",
            "EXXT.DE",
            "XLKS.MI",
            "XNAS.DE",
            "QQQ3.MI",
            "SMH",
            "SOXL.L",
            "BRK-B",
            "ASML",
            "LRCX",
            "TER",
            "AAPL",
            "STX",
            "TSLA",
            "SPCX",
            "ISRG",
            "NVDA",
            "AVGO",
            "ARM",
            "MRVL",
            "INTC",
            "AMD",
            "TSM",
            "MU",
            "QCOM",
            "HY9H.F",
            "NXPI",
            "MSFT",
            "CRM",
            "ADBE",
            "SNPS",
            "IBM",
            "PANW",
            "PLTR",
            "ANT",
            "CRWV",
            "NBIS",
            "GOOGL",
            "META",
            "NFLX",
            "AMZN",
            "LLY",
            "ARGX",
            "NTRA",
            "VRTX",
            "ABBV",
            "NVO",
            "KOG.OL",
            "RHM.DE",
            "SDV1.F",
            "HO.PA",
            "ETN",
            "GEV",
            "GE",
            "AIR",
            "MA",
            "FTK.DE",
            "NKE",
            "ETSY",
            "AD.AS",
            "BABA",
            "ABNB",
            "DIS",
            "SNDK",
            "IONQ",
            "KLAC",
            "005930.KS",
            "ORCL",
            "SAP",
            "SHEL",
            "BP",
            "SUZLON.BO",
            "SU.PA",
            "NESTE.HE",
            "OXY",
            "AMGN",
            "GILD",
            "UNH",
            "STNE",
            "PYPL",
            "^DJI",
            "%5EIXIC",
            "VTSMX",
            "SPY",
            "RSP",
            "VUSD.L",
            "EXXT.DE",
            "XLKS.MI",
            "^NDX",
            "XNAS.DE",
            "QQQ3.MI",
            "SMH",
            "SOXL.L",
            "BRK-B",
            "TDIV",
            "CSSPX.MI",
            "L8I7.DE",
            "QSL5.DE",
            "DFEN",
            "URTH",
            "EMIM.L",
            "INDA",
            "^BSESN",
            "^NSEI",
            "GLD",
            "GC=F",
            "SLV",
            "SI=F"
        ];

        /// <summary>
        /// List of tickers processed for quarterly stock average calculations.
        /// </summary>
        internal static readonly List<string> StockAverageTickers = 
        [
            "EXXT.DE",
            "XLKS.MI",
            "%5EIXIC",
            "ASML",
            "NVDA",
            "AMD",
            "PYPL",
            "GOOGL",
            "MSFT",
            "LRCX",
            "AAPL",
            "TER",
            "TSM",
            "ADBE",
            "ISRG",
            "META",
            "AVGO",
            "QCOM",
            "NKE",
            "NFLX",
            "CRM",
            "KLAC",
            "MU",
            "AMZN",
            "TSLA",
            "ETSY",
            "PLTR",
            "STNE",
            "DIS",
            "ABNB",
            "FTK.DE",
            "BRK-B",
            "VTSMX",
            "CSSPX.MI",
            "VUSD.L",
            "MA",
            "AIR",
            "OXY",
            "NXPI",
            "ORCL",
            "AD.AS",
            "BABA",
            "SRG",
            "SAP",
            "INTC",
            "SHEL",
            "BP",
            "^NDX",
            "GLD",
            "4GLD.DE",
            "SGBS.MI",
            "^DJI",
            "^BSESN",
            "^NSEI",
            "IBM",
            "ARM",
            "QQQ3.MI",
            "XAD6.DE",
            "NVO",
            "LLY",
            "KOG.OL",
            "RHM.DE",
            "SDV1.F",
            "HO.PA",
            "UNH",
            "SNPS",
            "HY9H.F",
            "SOXL.L",
            "QSL5.DE",
            "PANW",
            "SPCX",
            "3GOL.MI",
            "3SIL.MI",
            "GC=F",
            "SLV",
            "SI=F",
            "URTH",
            "RSP",
            "EMIM.L",
            "INDA",
            "SMH",
            "L8I7.DE",
            "DFEN",
            "SUZLON.BO",
            "GEV",
            "GE",
            "NESTE.HE",
            "STX",
            "IONQ",
            "MRVL",
            "SNDK",
            "TDIV",
            "ABBV",
            "VRTX",
            "GILD",
            "ARGX",
            "AMGN",
            "NTRA",
            "ETN",
            "SU.PA",
            "005930.KS",
            "SP2Q.DE",
            "XNAS.DE",
            "SPY",
            "ANT",
            "CRWV",
            "NBIS"
        ];
        
        /// <summary>
        /// Tickers that should be EXCLUDED from Financial Metrics calculations (EPS/BVPS).
        /// This typically includes indices, ETFs, or commodities where these ratios are not applicable.
        /// </summary>
        public static readonly List<string> IgnoredFinancialMetricsTickers =
        [
            "4GLD.DE",
            "SGBS.MI",
            "XAD6.DE",
            "3GOL.MI",
            "3SIL.MI",
            "VUSD.L",
            "EXXT.DE",
            "XLKS.MI",
            "XNAS.DE",
            "QQQ3.MI",
            "SMH",
            "SOXL.L",
            "BRK-B",
            "SPCX",
            "HY9H.F",
            "ANT",
            "CRWV",
            "NBIS",
            "KOG.OL",
            "RHM.DE",
            "SDV1.F",
            "HO.PA",
            "FTK.DE",
            "AD.AS",
            "005930.KS",
            "SUZLON.BO",
            "SU.PA",
            "NESTE.HE",
            "STNE",
            "^DJI",
            "%5EIXIC",
            "VTSMX",
            "SPY",
            "RSP",
            "^NDX",
            "TDIV",
            "CSSPX.MI",
            "L8I7.DE",
            "QSL5.DE",
            "DFEN",
            "URTH",
            "EMIM.L",
            "INDA",
            "^BSESN",
            "^NSEI",
            "GLD",
            "GC=F",
            "SLV",
            "SI=F"
        ];

        /// <summary>
        /// Defines the percentage ranges used to categorize market drops (e.g., 3-5%, 5-7%).
        /// </summary>
        internal static readonly List<PercentageInterval> PercentageIntervals =
        [
            new(3, 5),
            new(5, 7),
            new(7, 10),
            new(10, 15),
            new(15, 20),
            new(20, 30),
            new(30, 40),
            new(40, 100)
        ];

 
        /// This section is a heavy request for the Data Source; it limits the number of data points in output.
        /// Therefore, run this file in smaller time frames.
        /// Comment a set of date ranges each time.
        
        /// To comment or Uncomment: ctr+/         ; or: alt+Enter, and then select either Comment or Uncomment.
        /// 
        /// Verify the ticker in the first column of the output excel file while using the data.
        /// Run the File with different configurations of tickers in case information for new tickers is needed. 

        /// Defined year intervals used for historical performance comparison and data grouping.

        internal static readonly List<YearInterval> YearIntervals =
        [
            //1
            
            new(new DateTime(2024, 01, 01), new DateTime(2030, 12, 31)), // Current Period
            
            //2
            
            // new(new DateTime(2021, 01, 01), new DateTime(2023, 12, 31)),
            // new(new DateTime(2016, 01, 01), new DateTime(2020, 12, 31)),
            // new(new DateTime(2011, 01, 01), new DateTime(2015, 12, 31)),
            
            
            //3
            
            // new(new DateTime(2006, 01, 01), new DateTime(2010, 12, 31)),
            // new(new DateTime(1996, 01, 01), new DateTime(2005, 12, 31))
            
        ];

        /// <summary>
        /// Defines cyclic drop thresholds and corresponding stop-loss percentages.
        /// </summary>
        internal static readonly List<PercentageIntervalForStopLoss> PercentageIntervalsForStopLoss =
        [
            new(7, 4),
            new(10, 6),
            new(15, 10),
            new(20, 14),
            new(25, 18),
            new(30, 22),
            new(40, 30)
        ];
    }
}
