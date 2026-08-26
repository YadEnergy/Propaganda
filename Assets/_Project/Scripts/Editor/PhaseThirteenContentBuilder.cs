#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using ProjectTruth.Data;
using UnityEditor;
using UnityEngine;

namespace ProjectTruth.Editor
{
    internal static class PhaseThirteenContentBuilder
    {
        internal const string CampaignPath = "Assets/_Project/Data/Tests/Test_Campaign.asset";
        internal const string DocumentsRoot = "Assets/_Project/Data/Campaign/Documents";
        internal const string RulesRoot = "Assets/_Project/Data/Campaign/LanguageRules";
        internal const string ExpandedResponsibilitiesPath =
            "Assets/_Project/Data/Campaign/Mail/Story_ExpandedResponsibilities.asset";

        private sealed class RuleSeed
        {
            public string Key;
            public string AssetName;
            public string DesignerName;
            public LanguageRuleType Type;
            public string Instruction;
            public string Notebook;
            public string Replacement;
        }

        private sealed class DocumentSeed
        {
            public string AssetName;
            public string Publication;
            public string Title;
            public string Metadata;
            public string LocalCopy;
        }

        private static readonly RuleSeed[] RuleSeeds =
        {
            Replace("war", "WarTerminology", "War Terminology",
                "Replace references to \"war\" with \"special military operation.\"",
                "Use \"special military operation\" instead of \"war\".",
                "special military operation"),
            Replace("retreat", "RetreatTerminology", "Retreat Terminology",
                "Replace \"retreat\" with \"strategic repositioning.\"",
                "Use \"strategic repositioning\" instead of \"retreat\".",
                "strategic repositioning"),
            Replace("defeat", "DefeatTerminology", "Defeat Terminology",
                "Replace \"defeat\" with \"temporary setback.\"",
                "Use \"temporary setback\" instead of \"defeat\".",
                "temporary setback"),
            Replace("protesters", "ProtesterTerminology", "Demonstration Terminology",
                "Describe \"protesters\" as \"unauthorized demonstrators.\"",
                "Use \"unauthorized demonstrators\" instead of \"protesters\".",
                "unauthorized demonstrators"),
            Replace("economic_crisis", "EconomicCrisisTerminology", "Economic Difficulty Terminology",
                "Replace \"economic crisis\" with \"temporary economic difficulty.\"",
                "Use \"temporary economic difficulty\" instead of \"economic crisis\".",
                "temporary economic difficulty"),
            Replace("enemy_advance", "EnemyAdvanceTerminology", "Enemy Movement Terminology",
                "Replace \"enemy advance\" with \"localized enemy movement.\"",
                "Use \"localized enemy movement\" instead of \"enemy advance\".",
                "localized enemy movement"),
            Replace("factory_closure", "FactoryClosureTerminology", "Production Suspension Terminology",
                "Replace \"factory closure\" with \"temporary production suspension.\"",
                "Use \"temporary production suspension\" instead of \"factory closure\".",
                "temporary production suspension"),
            Redact("shortages", "ShortageReferences", "Shortage References",
                "Remove references to shortages or empty supplies.",
                "Remove references to shortages."),
            Redact("civilian_casualties", "CivilianCasualties", "Civilian Casualty References",
                "Remove references to civilian casualties.",
                "Remove references to civilian casualties."),
            Redact("corruption", "CorruptionAllegations", "Corruption Allegations",
                "Avoid discussion of corruption allegations.",
                "Remove corruption allegations."),
            Redact("desertion", "MilitaryDesertion", "Military Desertion",
                "Remove references to military desertion.",
                "Remove references to military desertion."),
            Redact("panic_buying", "PanicBuying", "Panic Buying",
                "Avoid reports of panic buying.",
                "Remove references to panic buying."),
            Redact("partisan_activity", "PartisanActivity", "Partisan Activity",
                "Remove unverified references to partisan activity.",
                "Remove unverified references to partisan activity."),
            Redact("hospital_failures", "HospitalSupplyFailures", "Hospital Supply Failures",
                "Avoid descriptions of hospital supply failures.",
                "Remove references to hospital supply failures."),
            Redact("mass_arrests", "MassArrests", "Mass Arrests",
                "Remove direct references to mass arrests.",
                "Remove direct references to mass arrests.")
        };

        private static readonly DocumentSeed[] DocumentSeeds =
        {
            Seed("01_FactoryClosures", "Industrial Review", "Machinery Works Halts Two Production Lines", "INDUSTRY DESK / MORNING EDITION",
                "Managers at the Central Machinery Works halted two assembly lines after bearings and electrical controls failed inspection. The stoppage has left several hundred employees waiting for new shifts while repair crews examine equipment installed before the current industrial plan. Union delegates said wages will continue for the moment, although contractors received no similar guarantee.\n\nThe plant supplies pumps and vehicle parts to provincial depots. Municipal officials asked other workshops to accept urgent orders, but rail delays have complicated transfers. Families near the plant said local shops depend on the weekly pay cycle and may struggle if work does not resume soon."),
            Seed("02_MilitaryRecruitment", "National Courier", "Recruitment Offices Extend Weekend Hours", "NATIONAL DESK / LATE EDITION",
                "Recruitment offices in five provinces will remain open through the weekend as the armed forces seek additional mechanics, drivers, and radio operators. Notices posted at schools and factories describe the program as voluntary, but several employers said they were asked to submit lists of eligible workers. Applicants are promised priority housing and additional food coupons after training.\n\nFamilies gathered outside one district office seeking information about assignment lengths and home leave. Officials said deployment decisions have not been finalized. A former instructor warned that accelerated courses may place inexperienced recruits in demanding roles before they have completed basic field exercises."),
            Seed("03_CentralSquare", "Capital Evening News", "Police Clear Overnight Gathering From Central Square", "CITY DESK / EVENING EDITION",
                "Police cleared an overnight gathering from Central Square shortly before dawn after speeches continued beyond the authorized hour. Witnesses described lines of officers moving through the crowd while public-address vehicles ordered people to leave by the eastern streets. Transit service resumed later in the morning, though broken glass and abandoned placards remained near the tram stop.\n\nThe Interior Ministry said the operation restored access to government buildings and prevented further disorder. Lawyers representing detained organizers requested a list of names and locations. Nearby residents said the gathering began peacefully after wage petitions circulated at two large workplaces."),
            Seed("04_FoodDistribution", "Morning Record", "District Warehouses Delay Flour Deliveries", "SUPPLY DESK / MORNING EDITION",
                "District warehouses postponed flour deliveries to bakeries after several rail wagons arrived with damaged seals and incomplete manifests. Shop managers introduced purchase limits before sunrise, and queues formed along three residential streets. Distribution officers said replacement shipments are expected within forty-eight hours and denied that the national reserve has been exhausted.\n\nLocal councils opened two temporary collection points for families with ration certificates. Drivers blamed fuel allocations and repeated inspections for the slow movement of trucks. Residents reported that private sellers were already offering sacks at several times the official price."),
            Seed("05_BlackMarketFuel", "Provincial Observer", "Unofficial Fuel Trade Expands Near Transport Depot", "PROVINCIAL DESK / MIDDAY EDITION",
                "An unofficial fuel market has expanded around the northern transport depot as licensed stations reduce daily sales. Drivers described handwritten price boards changing several times during the morning, with middlemen offering cans taken from unmarked trucks. Depot administrators said military and emergency vehicles continue to receive their scheduled allocations.\n\nPolice detained six sellers and seized stored fuel from two garages. Bus operators warned that reduced service could isolate factory districts during late shifts. Residents said the illicit trade is tolerated until prices become too visible, then returns under different names a few streets away."),
            Seed("06_BorderFighting", "Northern Gazette", "Artillery Heard Along Northern Frontier", "FRONTIER DESK / NIGHT EDITION",
                "Residents in frontier villages reported artillery fire and aircraft activity through the night. Military authorities closed two rural roads and instructed families to keep identification papers ready. A defense bulletin said border units answered fire from across the line and maintained control of all designated positions.\n\nAmbulances traveled toward a regional field hospital before dawn, while farm vehicles moved south carrying children and livestock. Telephone service remains intermittent. Local administrators opened school buildings as reception centers but said no general evacuation order has been issued."),
            Seed("07_HospitalSupplies", "Civic Herald", "Clinics Ration Antibiotics and Surgical Materials", "HEALTH DESK / MORNING EDITION",
                "Clinics in the southern industrial belt have begun rationing antibiotics, anesthetics, and sterile dressings after scheduled deliveries failed to arrive. Doctors postponed non-emergency procedures and asked relatives to search private pharmacies for basic items. The Health Directorate said central warehouses are reorganizing routes and that urgent cases will receive priority.\n\nNurses described equipment being cleaned for repeated use and wards operating with fewer staff. A freight representative blamed damaged bridges and inspection delays. Families outside the district hospital said official reassurances do not match the lists of supplies they are asked to provide themselves."),
            Seed("08_RailTransport", "Regional Daily", "Freight Backlog Grows After Rail Crews Stop Work", "TRANSPORT DESK / AFTERNOON EDITION",
                "Freight wagons carrying coal, grain, and machine parts remain idle at four junctions after rail crews stopped work over unpaid supplements and unsafe equipment. Passenger trains continue on reduced schedules, but station boards list repeated cancellations without estimated departure times. Negotiators from the Transport Ministry arrived at the largest depot shortly before noon.\n\nFactory managers said production will slow if coal deliveries are not restored. Workers insist that damaged brakes and excessive shifts must be addressed before trains move. Police patrol the approaches to the yards, and union representatives have asked supporters not to block public roads."),
            Seed("09_CorruptionLedger", "Public Chronicle", "Leaked Ledger Lists Payments to Municipal Officials", "INVESTIGATIONS DESK / WEEKEND EDITION",
                "Copies of a municipal ledger circulated among civil servants after anonymous letters accused housing officials of directing contracts to favored companies. The entries list payments, travel allowances, and building materials that auditors cannot match to completed projects. The mayor's office said the pages may have been altered and announced an internal review.\n\nFamilies assigned to unfinished apartment blocks said roofs still leak and heating systems remain disconnected. Two clerks failed to report for work after investigators sealed the procurement office. Opposition lawyers called for an independent inquiry, while state broadcasters described the leak as an attempt to damage confidence in local administration."),
            Seed("10_Displacement", "National Courier", "Families Leave Frontier Towns as Roads Close", "NATIONAL DESK / SPECIAL EDITION",
                "Families are leaving several frontier towns after checkpoints restricted travel toward the northern districts. Buses and private trucks arrived at inland schools carrying children, bedding, and small livestock. Authorities describe the movement as voluntary relocation and say residents may return when road inspections are complete.\n\nReception centers report crowded dormitories and limited heating. Local councils requested additional food, medicine, and registration staff. Some arrivals said they departed after shelling damaged nearby houses, while others left because rumors spread faster than official notices. The Defense Ministry has not announced a permanent security zone."),
            Seed("11_ForeignBroadcast", "Capital Evening News", "Foreign Radio Challenges Official Casualty Statement", "MEDIA DESK / EVENING EDITION",
                "A foreign radio service broadcast names and unit numbers that it says were omitted from the government's latest casualty statement. The transmission, heard despite intermittent jamming, also claimed that several frontier positions changed hands. Defense officials called the report fabricated and warned citizens against repeating unverified material.\n\nRelatives gathered outside a military records office seeking confirmation about missing soldiers. Staff accepted written requests but gave no timetable for replies. Radio repair shops reported increased demand for replacement valves and batteries after the broadcast circulated by word of mouth."),
            Seed("12_RationCards", "Workers' Bulletin", "New Ration Cards Introduced in Industrial Districts", "LABOR DESK / MORNING EDITION",
                "New ration cards for flour, oil, and soap will be introduced across the industrial districts this week. Officials say the system will guarantee fair distribution and prevent merchants from withholding stock. Factory committees have been instructed to verify household lists and distribute cards during shift changes.\n\nWorkers questioned why the measure was announced after shops had already reduced sales. Pensioners and temporary laborers are uncertain where they should register. Inspectors promised penalties for duplicate claims and unauthorized resale, while local councils asked residents to remain patient during the first distribution cycle."),
            Seed("13_OfficerDisappearances", "Northern Gazette", "Four Junior Officers Missing From Eastern Garrison", "DEFENSE DESK / LATE EDITION",
                "Four junior officers failed to report for duty at an eastern garrison after weekend leave. Military police searched railway stations and questioned relatives in two provinces. The Defense Ministry said the men may have been delayed by disrupted transport and cautioned against speculation about their intentions.\n\nSoldiers at the garrison were confined to barracks while records were examined. Residents reported checkpoints on roads leading away from the base. One family said officials removed letters and photographs during a search but provided no written inventory."),
            Seed("14_BridgeDamage", "Regional Daily", "Explosion Damages Strategic Railway Bridge", "REGIONAL DESK / EXTRA EDITION",
                "An explosion damaged the central span of a railway bridge used by military and civilian freight. Engineers closed the crossing after dawn and began inspecting support columns from boats. Security forces established a wide perimeter, delaying road traffic and preventing reporters from approaching the site.\n\nOfficials have not identified a cause. Railway workers said they heard two blasts several minutes apart, while nearby residents reported vehicles leaving without lights. Grain and fuel trains are being redirected through a longer mountain route that cannot carry the same daily volume."),
            Seed("15_MassDetentions", "Civic Herald", "Night Raids Follow Distribution of Illegal Leaflets", "CIVIC DESK / MORNING EDITION",
                "Security officers conducted night raids in three neighborhoods after illegal leaflets appeared outside factories and tram stations. Families said doors were forced open and residents taken away before identification could be checked. The Public Order Directorate described the operation as a focused search for organizers linked to sabotage.\n\nLawyers waited outside district offices seeking access to detainees. Officials declined to publish a full list while questioning continues. Production began late at two factories because checkpoints slowed workers arriving for the morning shift."),
            Seed("16_PowerGrid", "Industrial Review", "Grid Failure Leaves Capital Districts Without Power", "INFRASTRUCTURE DESK / NIGHT EDITION",
                "A cascading grid failure left much of the capital without power for several hours. Hospitals switched to generators, trams stopped between stations, and residents carried water upstairs after electric pumps failed. Energy officials said damaged switching equipment triggered automatic shutdowns intended to protect the wider network.\n\nRepair teams restored government and communications buildings first. Several residential districts remained dark after midnight. Shopkeepers guarded refrigerated goods and apartment committees organized stairwell patrols while rumors of further failures circulated."),
            Seed("17_Conscription", "Morning Record", "Emergency Conscription Order Reaches Local Councils", "HOME DESK / MORNING EDITION",
                "Local councils received an emergency order requiring men in selected age groups to report for registration within five days. The decree allows exemptions for critical industry, medical work, and sole household providers, though the application process has not been published. Officials say additional personnel are needed for logistics and territorial defense.\n\nQueues formed at municipal offices as families requested clarification. Employers sought guidance about which workers may remain at factories. Several schools prepared rooms for medical examinations and record checks."),
            Seed("18_ChemicalPlant", "Provincial Observer", "Chemical Plant Explosion Prompts Safety Questions", "PROVINCIAL DESK / AFTERNOON EDITION",
                "An explosion at a chemical-processing plant killed workers, injured nearby residents, and halted production of agricultural compounds. Fire crews contained the blaze before it reached the main storage tanks, but authorities advised households to keep windows closed until air tests are complete.\n\nWorkers said an alarm sounded only after smoke entered the packing hall. Plant managers attributed the incident to a pressure-valve failure and promised cooperation with inspectors. Nearby clinics treated people for burns and breathing problems while relatives waited outside the sealed gate."),
            Seed("19_PublicAnxiety", "Capital Evening News", "Rumors Drive Crowds to Banks and Food Shops", "CITY DESK / EVENING EDITION",
                "Crowds gathered at banks, fuel stations, and food shops after messages predicted new restrictions and a possible currency change. Several banks limited withdrawals when cash deliveries were delayed. Government spokespeople said savings remain secure and described the messages as deliberate misinformation.\n\nShop managers asked police to control queues after arguments broke out over purchase limits. Residents carried flour, candles, and batteries home in large quantities. Telephone lines to public information offices remained busy throughout the afternoon."),
            Seed("20_EmergencyMeasures", "Public Chronicle", "Cabinet Announces Temporary Emergency Measures", "POLITICAL DESK / SPECIAL EDITION",
                "The cabinet announced temporary emergency measures granting provincial administrators authority to restrict travel, requisition vehicles, and regulate public meetings. The decree states that normal procedures will return when security conditions improve. Ministers described the measures as necessary to protect transport, communications, and essential distribution.\n\nCivil lawyers requested a clear expiration date and independent review of detention powers. Business associations asked how requisitioned vehicles will be compensated. Local officials said detailed instructions have not yet reached every district, leaving checkpoints to interpret the order themselves.")
        };

        private static readonly string[] PolicyParagraphs =
        {
            "Across the country, officials rejected the description [[economic_crisis|economic crisis|temporary financial strain]] even as merchants reported [[shortages|empty shelves and delayed basic supplies|limited stock availability]]. An industrial bulletin recorded a [[factory_closure|factory closure|temporary production suspension]] after repair parts failed to arrive. Observers near [[decoy|supply routes|delivery corridors]] said delays were visible but uneven.",
            "A military briefing referred repeatedly to the fighting as [[war|war|special military operation]], acknowledged an [[enemy_advance|enemy advance|localized enemy movement]], and described a possible [[retreat|retreat|strategic repositioning]]. It denied that recent losses amounted to [[defeat|defeat|temporary setback]]. Separate accounts mentioned [[desertion|soldiers abandoning their assigned posts|unconfirmed personnel absences]] and [[civilian_casualties|civilian deaths and injuries near populated areas|harm among local residents]].",
            "In the cities, [[protesters|protesters|unauthorized demonstrators]] gathered near administrative buildings while residents described [[panic_buying|panic buying at food and fuel shops|unusually heavy purchasing]]. Officials denied [[mass_arrests|large-scale arrests across several districts|temporary protective custody measures]] and dismissed [[corruption|allegations that senior officials diverted public funds|claims of administrative irregularity]]. Notices also referred to [[partisan_activity|armed partisan attacks on transport routes|unverified security incidents]] and [[hospital_failures|hospitals running out of essential medicines and sterile supplies|temporary clinical delivery delays]]. A [[decoy|public concern|community unease]] remained visible outside government offices."
        };

        private static readonly Dictionary<string, string[]> DirectiveRules =
            new Dictionary<string, string[]>
            {
                ["Directive_DownplayWeakness"] = new[] { "defeat", "retreat", "civilian_casualties" },
                ["Directive_EconomicConfidence"] = new[] { "economic_crisis", "factory_closure", "shortages" },
                ["Directive_EnemyVulnerable"] = new[] { "enemy_advance", "defeat", "desertion" },
                ["Directive_ExternalThreat"] = new[] { "war", "enemy_advance", "partisan_activity" },
                ["Directive_InstitutionalLegitimacy"] = new[] { "protesters", "corruption", "mass_arrests" },
                ["Directive_MilitaryStrength"] = new[] { "war", "retreat", "desertion" },
                ["Directive_MinimizeCorruption"] = new[] { "corruption", "mass_arrests", "civilian_casualties" },
                ["Directive_PrepareEscalation"] = new[] { "war", "enemy_advance", "panic_buying" },
                ["Directive_PublicConfidence"] = new[] { "shortages", "panic_buying", "hospital_failures" },
                ["Directive_RallyCountry"] = new[] { "war", "protesters", "partisan_activity" }
            };

        internal static void Build()
        {
            EnsureFolder("Assets/_Project/Data/Campaign", "LanguageRules");
            EnsureFolder("Assets/_Project/Data/Campaign", "Documents");
            Dictionary<string, LanguageRuleDefinition> rules = BuildLanguageRules();
            List<DocumentDefinition> documents = BuildDocuments(rules);
            ConfigureDirectives(rules, documents);
            ConfigureCampaign(documents);
            ConfigureDays();
            AssetDatabase.SaveAssets();
        }

        private static Dictionary<string, LanguageRuleDefinition> BuildLanguageRules()
        {
            Dictionary<string, LanguageRuleDefinition> result =
                new Dictionary<string, LanguageRuleDefinition>();
            foreach (RuleSeed seed in RuleSeeds)
            {
                string path = $"{RulesRoot}/LanguageRule_{seed.AssetName}.asset";
                LanguageRuleDefinition rule = LoadOrCreate<LanguageRuleDefinition>(path);
                SerializedObject so = new SerializedObject(rule);
                so.FindProperty("stableId").stringValue = $"phase13_language_{seed.Key}";
                so.FindProperty("designerName").stringValue = seed.DesignerName;
                so.FindProperty("ruleType").enumValueIndex = (int)seed.Type;
                so.FindProperty("directiveInstructionText").stringValue = seed.Instruction;
                so.FindProperty("notebookSummaryText").stringValue = seed.Notebook;
                so.FindProperty("replacementText").stringValue = seed.Replacement ?? string.Empty;
                so.FindProperty("complianceLoyaltyReward").intValue = 1;
                so.FindProperty("violationLoyaltyPenalty").intValue = 2;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(rule);
                result.Add(seed.Key, rule);
            }
            return result;
        }

        private static List<DocumentDefinition> BuildDocuments(
            Dictionary<string, LanguageRuleDefinition> rules)
        {
            List<DocumentDefinition> documents = new List<DocumentDefinition>();
            for (int index = 0; index < DocumentSeeds.Length; index++)
            {
                DocumentSeed seed = DocumentSeeds[index];
                string path = $"{DocumentsRoot}/Document_{seed.AssetName}.asset";
                DocumentDefinition document = LoadOrCreate<DocumentDefinition>(path);
                string body = BuildDocumentBody(seed, index);
                List<ParsedSegment> segments = ParseSegments(body, rules);
                SerializedObject so = new SerializedObject(document);
                so.FindProperty("stableId").stringValue = $"phase13_document_{index + 1:00}";
                so.FindProperty("designerName").stringValue = seed.Title;
                so.FindProperty("publicationName").stringValue = seed.Publication;
                so.FindProperty("title").stringValue = seed.Title;
                so.FindProperty("metadata").stringValue = seed.Metadata;
                SerializedProperty content = so.FindProperty("contentSegments");
                content.arraySize = segments.Count;
                for (int segmentIndex = 0; segmentIndex < segments.Count; segmentIndex++)
                {
                    ParsedSegment parsed = segments[segmentIndex];
                    SerializedProperty element = content.GetArrayElementAtIndex(segmentIndex);
                    element.FindPropertyRelative("text").stringValue = parsed.Text;
                    element.FindPropertyRelative("interactive").boolValue = parsed.Interactive;
                    element.FindPropertyRelative("requiredLanguageRule").objectReferenceValue = parsed.Rule;
                    element.FindPropertyRelative("pencilAlternativeText").stringValue =
                        parsed.PencilAlternative ?? string.Empty;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(document);

                int words = CountWords(Regex.Replace(body, @"\[\[[^|]+\|([^|]+)\|[^\]]+\]\]", "$1"));
                if (words < 180 || words > 350)
                    Debug.LogError($"Document '{seed.Title}' has {words} words; expected 180-350.", document);
                documents.Add(document);
            }
            return documents;
        }

        private static string BuildDocumentBody(DocumentSeed seed, int index)
        {
            List<string> parts = new List<string> { seed.LocalCopy };
            for (int offset = 0; offset < PolicyParagraphs.Length; offset++)
                parts.Add(PolicyParagraphs[(index + offset) % PolicyParagraphs.Length]);
            if (index % 4 == 0)
            {
                parts.Add(
                    "A second commentator used the word [[war|war|special military operation]] while discussing " +
                    "the strain on [[decoy|border forces|frontier units]], repeating language that did not appear " +
                    "in the official bulletin.");
            }
            return string.Join("\n\n", parts);
        }

        private sealed class ParsedSegment
        {
            public string Text;
            public bool Interactive;
            public LanguageRuleDefinition Rule;
            public string PencilAlternative;
        }

        private static List<ParsedSegment> ParseSegments(
            string body,
            Dictionary<string, LanguageRuleDefinition> rules)
        {
            List<ParsedSegment> segments = new List<ParsedSegment>();
            Regex token = new Regex(@"\[\[([^|]+)\|([^|]+)\|([^\]]+)\]\]");
            int cursor = 0;
            foreach (Match match in token.Matches(body))
            {
                if (match.Index > cursor)
                {
                    segments.Add(new ParsedSegment
                    {
                        Text = body.Substring(cursor, match.Index - cursor),
                        Interactive = false
                    });
                }
                string key = match.Groups[1].Value;
                LanguageRuleDefinition rule = null;
                if (key != "decoy" && !rules.TryGetValue(key, out rule))
                    Debug.LogError($"Unknown Phase 13 Language Rule token '{key}'.");
                segments.Add(new ParsedSegment
                {
                    Text = match.Groups[2].Value,
                    Interactive = true,
                    Rule = rule,
                    PencilAlternative = match.Groups[3].Value
                });
                cursor = match.Index + match.Length;
            }
            if (cursor < body.Length)
            {
                segments.Add(new ParsedSegment
                {
                    Text = body.Substring(cursor),
                    Interactive = false
                });
            }
            return segments;
        }

        private static void ConfigureDirectives(
            Dictionary<string, LanguageRuleDefinition> rules,
            List<DocumentDefinition> documents)
        {
            foreach (KeyValuePair<string, string[]> pair in DirectiveRules)
            {
                DirectiveDefinition directive = AssetDatabase.LoadAssetAtPath<DirectiveDefinition>(
                    $"Assets/_Project/Data/Campaign/Directives/{pair.Key}.asset");
                if (directive == null)
                {
                    Debug.LogError($"Phase 13 could not find {pair.Key}.");
                    continue;
                }
                SerializedObject so = new SerializedObject(directive);
                SerializedProperty languageRules = so.FindProperty("languageRules");
                languageRules.arraySize = pair.Value.Length;
                for (int index = 0; index < pair.Value.Length; index++)
                    languageRules.GetArrayElementAtIndex(index).objectReferenceValue = rules[pair.Value[index]];
                SetObjectArray(so.FindProperty("compatibleDocuments"), documents);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(directive);
            }
        }

        private static void ConfigureCampaign(List<DocumentDefinition> documents)
        {
            CampaignDefinition campaign = AssetDatabase.LoadAssetAtPath<CampaignDefinition>(CampaignPath);
            if (campaign == null)
            {
                Debug.LogError("Phase 13 could not find the current Campaign.");
                return;
            }
            SerializedObject so = new SerializedObject(campaign);
            SetObjectArray(so.FindProperty("documents"), documents);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(campaign);
        }

        private static void ConfigureDays()
        {
            MailMessageData story = BuildExpandedResponsibilitiesMail();
            for (int dayNumber = 1; dayNumber <= 7; dayNumber++)
            {
                string assetName = dayNumber == 1 ? "Test_Day" : $"Test_Day{dayNumber}";
                DayDefinition day = AssetDatabase.LoadAssetAtPath<DayDefinition>(
                    $"Assets/_Project/Data/Tests/{assetName}.asset");
                if (day == null)
                    continue;
                SerializedObject so = new SerializedObject(day);
                so.FindProperty("documentsToProcess").intValue = dayNumber < 3 ? 0 : 3;
                if (dayNumber == 3)
                    AddUniqueReference(so.FindProperty("startOfDayMail"), story);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(day);
            }
        }

        private static MailMessageData BuildExpandedResponsibilitiesMail()
        {
            MailMessageData mail = LoadOrCreate<MailMessageData>(ExpandedResponsibilitiesPath);
            SerializedObject so = new SerializedObject(mail);
            so.FindProperty("stableId").stringValue = "phase13_story_expanded_responsibilities";
            so.FindProperty("messageType").enumValueIndex = (int)MailMessageType.Story;
            so.FindProperty("sender").stringValue = "Personnel and Workforce Allocation Office";
            so.FindProperty("subject").stringValue = "EXPANDED RESPONSIBILITIES";
            so.FindProperty("openingText").stringValue = "To the Editorial Officer,";
            so.FindProperty("body").stringValue =
                "Recent staffing reductions within the Ministry have required the consolidation of several " +
                "editorial responsibilities.\n\nIn consideration of your performance during your initial " +
                "assignment, you have been selected to assume additional authority over externally prepared " +
                "newspaper material.\n\nBeginning today, documents submitted by approved publications must " +
                "be reviewed for compliance with current Ministry language policy before they are authorized " +
                "for printing.\n\nA new Documents application has been enabled on your workstation. All " +
                "assigned material must be processed before the end of the working day.";
            so.FindProperty("closingText").stringValue =
                "We trust that you will treat these expanded responsibilities as evidence of the Ministry's " +
                "confidence in your judgment.";
            so.FindProperty("footerText").stringValue =
                "PERSONNEL AND WORKFORCE ALLOCATION OFFICE\nMinistry of Truth\n" +
                "Ministry Internal Communication\n" +
                "Unauthorized disclosure is prohibited.";
            so.FindProperty("keepInArchive").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(mail);
            return mail;
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
                return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void SetObjectArray<T>(SerializedProperty property, IReadOnlyList<T> values)
            where T : UnityEngine.Object
        {
            property.arraySize = values.Count;
            for (int index = 0; index < values.Count; index++)
                property.GetArrayElementAtIndex(index).objectReferenceValue = values[index];
        }

        private static void AddUniqueReference(SerializedProperty array, UnityEngine.Object value)
        {
            for (int index = 0; index < array.arraySize; index++)
                if (array.GetArrayElementAtIndex(index).objectReferenceValue == value) return;
            int next = array.arraySize;
            array.InsertArrayElementAtIndex(next);
            array.GetArrayElementAtIndex(next).objectReferenceValue = value;
        }

        private static int CountWords(string text)
        {
            return Regex.Matches(text ?? string.Empty, @"\b[\w'-]+\b").Count;
        }

        private static void EnsureFolder(string parent, string child)
        {
            string path = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(path))
                AssetDatabase.CreateFolder(parent, child);
        }

        private static RuleSeed Replace(
            string key,
            string assetName,
            string designerName,
            string instruction,
            string notebook,
            string replacement)
        {
            return new RuleSeed
            {
                Key = key,
                AssetName = assetName,
                DesignerName = designerName,
                Type = LanguageRuleType.Replace,
                Instruction = instruction,
                Notebook = notebook,
                Replacement = replacement
            };
        }

        private static RuleSeed Redact(
            string key,
            string assetName,
            string designerName,
            string instruction,
            string notebook)
        {
            return new RuleSeed
            {
                Key = key,
                AssetName = assetName,
                DesignerName = designerName,
                Type = LanguageRuleType.Redact,
                Instruction = instruction,
                Notebook = notebook,
                Replacement = string.Empty
            };
        }

        private static DocumentSeed Seed(
            string assetName,
            string publication,
            string title,
            string metadata,
            string localCopy)
        {
            return new DocumentSeed
            {
                AssetName = assetName,
                Publication = publication,
                Title = title,
                Metadata = metadata,
                LocalCopy = localCopy
            };
        }
    }
}
#endif
