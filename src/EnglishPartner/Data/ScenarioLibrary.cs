using System;
using System.Collections.Generic;
using EnglishPartner.Models;

namespace EnglishPartner.Data;

/// <summary>
/// Built-in offline speaking scenarios. Every scenario has three guided turns with key expressions,
/// sample answers and a short coaching tip.
/// </summary>
public static class ScenarioLibrary
{
    public const string DefaultScenarioId = "greetings";

    public static IReadOnlyList<Scenario> All { get; } = CreateAll();

    public static Scenario Default => GetById(DefaultScenarioId);

    public static Scenario GetById(string id)
    {
        foreach (var scenario in All)
        {
            if (string.Equals(scenario.Id, id, StringComparison.Ordinal))
                return scenario;
        }

        return All[0];
    }

    static KeywordGroup K(string label, string display, params string[] variants) =>
        new(label, display, variants);

    static ScenarioTurn T(
        string line,
        string zh,
        KeywordGroup[] groups,
        string[] samples,
        string tip,
        int targetWords) =>
        new(line, zh, groups, samples, tip, targetWords);

    static IReadOnlyList<Scenario> CreateAll() =>
    [
        new Scenario(
            "greetings",
            "日常寒暄",
            "初次见面与周末计划",
            "聊",
            "A1",
            "日常",
            "能用简单英文完成自我介绍、回应近况并自然结束对话",
            "你在语言交换活动上第一次见到陪练伙伴 Alex，需要完成一段轻松的三轮寒暄。",
            [
                T(
                    "Hi there! I'm Alex. Nice to meet you. What's your name?",
                    "嗨！我是 Alex，很高兴认识你。你叫什么名字？",
                    [
                        K("介绍姓名", "My name is... / I'm...",
                            "my name is", "i'm", "i am", "call me"),
                        K("回应问候", "Nice to meet you",
                            "nice to meet you", "good to meet you", "glad to meet you", "pleasure to meet you"),
                    ],
                    ["Hi Alex, nice to meet you. My name is Lin, and I'm from Beijing."],
                    "先回应 Nice to meet you，再用 My name is... 或 I'm... 介绍自己，最后可以补一句你来自哪里。",
                    8),
                T(
                    "Nice to meet you too, Lin! So, how are you doing today?",
                    "我也很高兴认识你，Lin！你今天过得怎么样？",
                    [
                        K("表达近况", "I'm good / doing well",
                            "i'm good", "i am good", "i'm fine", "i am fine", "i'm great", "i am great",
                            "doing well", "pretty good", "not bad"),
                        K("补充今天的事", "Today I... / a busy day",
                            "today i", "today was", "today is", "my day", "this morning",
                            "busy morning", "busy day", "i had"),
                        K("把问题抛回去", "How about you?",
                            "how about you", "what about you", "and you", "how are you"),
                    ],
                    ["I'm doing pretty good today, thanks. I had a busy morning at work, but now I'm relaxing. How about you?"],
                    "回答感受 + 补充一点今天做了什么，最后用 How about you? 把问题抛回去。",
                    12),
                T(
                    "I'm doing well too, thanks. It was really nice talking to you. Do you have any plans for the weekend?",
                    "我也挺好的，谢谢。和你聊天很开心。你周末有什么安排吗？",
                    [
                        K("周末安排", "I'm going to... / I plan to...",
                            "i'm going to", "i am going to", "i plan to", "i'll", "i will", "i want to",
                            "this weekend", "on the weekend"),
                        K("活动内容", "rest / see friends / go hiking",
                            "rest", "relax", "stay home", "stay at home", "see friends", "meet friends",
                            "go hiking", "watch a movie", "read", "exercise", "go shopping", "visit"),
                        K("礼貌收尾", "Nice talking to you / Have a nice weekend",
                            "nice talking to you", "nice chatting with you", "good talking to you",
                            "see you", "have a nice weekend", "have a good weekend"),
                    ],
                    ["I'm going to stay at home and read a book this weekend. Maybe I'll also watch a movie. It was nice talking to you. Have a nice weekend!"],
                    "用 I'm going to... / I plan to... 说安排，结尾回一句 Have a nice weekend!",
                    12),
            ]),

        new Scenario(
            "ordering",
            "餐厅点餐",
            "点主食、加配菜与结账",
            "餐",
            "A1",
            "生活",
            "能用礼貌句型点餐、询问配菜与价格，并选择支付方式",
            "你在一家美式餐厅，服务员过来帮你点餐。请完成点餐、加菜和结账三轮对话。",
            [
                T(
                    "Good evening! Welcome to Sunny Cafe. Are you ready to order?",
                    "晚上好！欢迎来到 Sunny Cafe。您准备好点餐了吗？",
                    [
                        K("表示准备点餐", "I'm ready / I'd like to order",
                            "yes", "i'm ready", "i am ready", "ready to order", "i'd like to order",
                            "i would like to order", "can i order", "may i order"),
                        K("说出主食", "I'd like... / Can I have...?",
                            "i'd like", "i would like", "can i get", "can i have", "could i have",
                            "i'll have", "i will have", "a burger", "a sandwich", "pasta", "chicken",
                            "salad", "soup", "steak", "pizza"),
                        K("点饮料", "a glass of water / coffee",
                            "water", "coffee", "tea", "juice", "coke", "lemonade", "something to drink", "a drink"),
                    ],
                    ["Yes, I'm ready. I'd like a chicken sandwich, please. And can I have a glass of water?"],
                    "用 I'd like... / Can I have...? 点餐，加上 please 更礼貌；可以同时说主食和饮料。",
                    12),
                T(
                    "Sure, one chicken sandwich and a glass of water. Would you like anything else, like a side salad or fries?",
                    "好的，一份鸡肉三明治和一杯水。还要别的吗，比如配菜沙拉或薯条？",
                    [
                        K("加配菜", "Yes, please. Can I have...?",
                            "yes please", "i'd like", "i would like", "can i have", "could i get",
                            "i'll take", "add", "fries", "a salad", "side salad", "soup"),
                        K("表示点完了", "That's all, thank you",
                            "that's all", "that is all", "that's it", "no thanks", "nothing else",
                            "no more", "i'm good"),
                        K("询问价格", "How much does it cost?",
                            "how much", "price", "cost", "total"),
                    ],
                    ["Yes, please. Can I have a side salad with that? And that's all, thank you. How much does it cost?"],
                    "用 Yes, please. 接住问题，再用 Can I have...? 加配菜；最后说 That's all 表示点完了。",
                    14),
                T(
                    "The salad is on the house. Your total comes to twelve dollars. Will you be paying by card or cash?",
                    "沙拉我们免费赠送。一共十二美元。您刷卡还是付现金？",
                    [
                        K("支付方式", "by card / in cash",
                            "by card", "card", "credit card", "debit card", "by cash", "in cash",
                            "cash", "apple pay", "pay by"),
                        K("确认与递卡", "Sure / Here you are",
                            "pay", "here you are", "here is", "sure", "okay", "thank you", "thanks", "sounds good"),
                        K("索要收据", "Could I have the receipt?",
                            "receipt", "invoice", "copy of the receipt", "bill"),
                    ],
                    ["I'll pay by card, please. Here is my card. Could I have the receipt, please?"],
                    "用 I'll pay by card / in cash 回答支付方式，再礼貌地问 Could I have the receipt?",
                    10),
            ]),

        new Scenario(
            "directions",
            "街头问路",
            "问去火车站的路",
            "路",
            "A2",
            "旅行",
            "能礼貌地问路、复述路线确认方向并询问步行时间",
            "你在陌生城市旅行，想去火车站，于是向路边一位热心的路人求助。",
            [
                T(
                    "Hello! You look a little lost. Can I help you find something?",
                    "你好！你看起来有点迷路。需要我帮你找什么地方吗？",
                    [
                        K("引起注意", "Excuse me...",
                            "excuse me", "sorry to bother you", "could you help me", "can you help me", "do you know"),
                        K("说明要找的地方", "I'm looking for... / Where is...?",
                            "i'm looking for", "i am looking for", "where is", "where's",
                            "how do i get to", "how can i get to", "can you tell me where", "could you tell me where"),
                        K("目的地", "the train station",
                            "train station", "railway station", "the station", "museum", "library", "airport", "bus stop"),
                    ],
                    ["Excuse me, I'm looking for the train station. Could you tell me where it is?"],
                    "先用 Excuse me 引起注意，再用 I'm looking for... / Could you tell me where...? 问路。",
                    11),
                T(
                    "No problem. The train station is about ten minutes away. Go straight down this street and turn left at the bank.",
                    "没问题。火车站大约十分钟路程。沿这条街直走，在银行那里左转。",
                    [
                        K("复述路线", "Go straight / turn left",
                            "go straight", "turn left", "turn right", "at the bank", "so i", "let me repeat"),
                        K("表示听懂了", "Got it / I see",
                            "okay", "i see", "got it", "i understand", "right"),
                        K("询问距离与时间", "How long does it take?",
                            "how long", "how far", "ten minutes", "on foot", "walking distance", "walk"),
                    ],
                    ["Got it. So I go straight and turn left at the bank. How long does it take on foot?"],
                    "重复关键路线确认没听错，再用 How long does it take? 问步行时间。",
                    13),
                T(
                    "It takes about ten minutes on foot. After you turn left, you'll see a big clock tower. The station is right behind it. Do you need help with anything else?",
                    "步行大约十分钟。左转后你会看到一座大钟楼，车站在它后面。还需要其他帮助吗？",
                    [
                        K("确认地标", "behind the clock tower",
                            "clock tower", "behind the clock tower", "behind it", "left at the bank", "ten minutes"),
                        K("表达感谢", "Thank you so much",
                            "thank you", "thanks", "thank you so much", "much appreciated",
                            "you've been helpful", "very helpful"),
                        K("礼貌道别", "Have a nice day",
                            "have a nice day", "have a good day", "goodbye", "bye", "see you"),
                    ],
                    ["Thank you so much! So it's behind the clock tower, right? You've been really helpful. Have a nice day!"],
                    "先道谢，再利用地标确认一遍，最后用 Have a nice day 礼貌结束。",
                    11),
            ]),

        new Scenario(
            "hotel",
            "酒店入住",
            "办理入住与确认设施",
            "宿",
            "A2",
            "旅行",
            "能说明预订信息、出示证件并确认早餐、WiFi 和退房时间",
            "你抵达提前预订好的 Harbour Hotel，在前台办理入住手续。",
            [
                T(
                    "Good afternoon, welcome to Harbor Hotel. How can I help you today?",
                    "下午好，欢迎来到 Harbour Hotel。今天有什么可以帮您？",
                    [
                        K("说明预订", "I have a reservation",
                            "i have a reservation", "i booked", "i have a booking", "booked a room",
                            "reservation for", "a room"),
                        K("姓名与晚数", "My name is... / for two nights",
                            "my name is", "under my name", "under the name", "for two nights",
                            "for three nights", "for one night", "for a week"),
                        K("办理入住", "I'd like to check in",
                            "i'd like to check in", "i would like to check in", "check in", "checking in",
                            "i'm here to check in", "i am here to check in"),
                    ],
                    ["Hi, I have a reservation for two nights. My name is Lin, and I'd like to check in, please."],
                    "用 I have a reservation for... 说明预订，再用 My name is... 和 I'd like to check in 表明来意。",
                    13),
                T(
                    "Welcome, Mr. Lin. I see a double room for two nights, with breakfast included. Could I see your passport, please?",
                    "欢迎，Lin 先生。我看到您订了一间双人房，住两晚，含早餐。可以看一下您的护照吗？",
                    [
                        K("出示证件", "Here is my passport / Here you are",
                            "here is my passport", "here's my passport", "here you are", "here it is",
                            "sure", "of course", "my passport"),
                        K("确认预订细节", "breakfast / double room / two nights",
                            "breakfast", "double room", "two nights", "included", "is breakfast included",
                            "what time is breakfast"),
                        K("询问 WiFi", "What is the WiFi password?",
                            "wifi", "wi-fi", "internet", "password", "wifi password"),
                    ],
                    ["Of course, here is my passport. Could you confirm that breakfast is included? And what is the WiFi password?"],
                    "递证件时说 Here you are 或 Here is my passport，再确认早餐、WiFi 等信息。",
                    13),
                T(
                    "Yes, breakfast is served from seven to ten every morning. The WiFi password is on your key card. Your room is on the fifth floor. Is there anything else you need?",
                    "是的，早餐每天早上七点到十点供应。WiFi 密码在您的房卡上。房间在五楼。还需要别的吗？",
                    [
                        K("确认时间与楼层", "the fifth floor / from seven to ten",
                            "fifth floor", "room is on", "seven to ten", "breakfast from", "key card", "wifi password"),
                        K("询问退房或行李", "What is the checkout time?",
                            "checkout time", "check out time", "when is checkout", "luggage",
                            "store my bags", "keep my luggage", "elevator", "lift"),
                        K("感谢与结束", "Thank you / That's all",
                            "thank you", "thanks", "that's all", "that is all", "great", "perfect"),
                    ],
                    ["Great, breakfast is from seven to ten and my room is on the fifth floor. What is the checkout time? And could you keep my luggage after checkout?"],
                    "重复确认楼层和早餐时间，再问退房时间或能否寄存行李。",
                    16),
            ]),

        new Scenario(
            "interview",
            "求职面试",
            "自我介绍、动机与反问",
            "聘",
            "B1",
            "职场",
            "能有条理地介绍经历与优势，说明求职动机并提出反问",
            "你正在参加一家公司的初级岗位面试，面试官想了解你的经历、优势和未来规划。",
            [
                T(
                    "Thanks for coming in today. To start, could you tell me a little about yourself?",
                    "感谢你今天前来。首先，可以简单介绍一下你自己吗？",
                    [
                        K("介绍身份与背景", "My name is... / I studied...",
                            "my name is", "i'm", "i am", "i work as", "i'm currently", "i graduated", "i studied"),
                        K("说明经验", "I've worked as... / experience in",
                            "i have experience in", "i've worked", "i have worked", "worked as",
                            "internship", "i've been working", "years of experience", "background in"),
                        K("突出优势", "I'm good at...",
                            "good at", "skilled in", "strong", "strength", "i enjoy",
                            "passionate about", "i'm good with", "i am good with"),
                    ],
                    ["My name is Lin, and I studied business in college. I've worked as a marketing assistant for two years, and I'm good at writing and working with data."],
                    "用 2–3 句概括你是谁、做过什么、擅长什么，避免只报名字。",
                    17),
                T(
                    "That's a solid background. Why are you interested in this position at our company?",
                    "背景不错。你为什么对我们公司的这个职位感兴趣？",
                    [
                        K("表达对职位的兴趣", "I'm interested in this role",
                            "i'm interested in", "i am interested in", "i'd like to", "i would like to",
                            "i want to", "the position", "this role", "the job"),
                        K("说明原因", "because... / your company...",
                            "because", "your company", "grow", "learn", "develop", "challenge",
                            "mission", "products", "reputation", "team"),
                        K("连接自身优势", "My skills / I can contribute",
                            "my skills", "contribute", "i can contribute", "good fit", "fit", "experience", "match", "value"),
                    ],
                    ["I'm interested in this role because your company builds products I really admire. I'd like to grow my marketing skills and contribute to your team."],
                    "用 I'm interested in... because... 说动机，并连接自己的技能或公司吸引你的地方。",
                    16),
                T(
                    "Great. Where do you see yourself in three years, and do you have any questions for me?",
                    "很好。你觉得自己三年后会是什么样子？另外，你有什么问题要问我吗？",
                    [
                        K("三年规划", "In three years, I hope to...",
                            "in three years", "three years from now", "i see myself", "i hope to",
                            "i'd like to", "i would like to", "i want to", "grow into", "become", "lead", "manage"),
                        K("反问面试官", "Could I ask...?",
                            "i have a question", "could i ask", "can i ask", "what does", "what is",
                            "how do you", "team culture", "next steps", "training", "success"),
                        K("感谢收尾", "Thank you for your time",
                            "thank you", "thanks", "thanks for your time", "look forward",
                            "hearing from you", "opportunity"),
                    ],
                    ["In three years, I hope to grow into a team leader and deepen my skills. Could I ask what success looks like in this role? Thank you for your time."],
                    "先答三年规划（I hope to...），再准备一个关于团队或成长的问题，最后感谢面试官。",
                    20),
            ]),

        new Scenario(
            "clinic",
            "看医生",
            "描述症状与确认用药",
            "医",
            "A2",
            "生活",
            "能描述症状、持续时间与用药情况，并问清服药方法和复诊安排",
            "你感觉不太舒服，来到诊所向医生描述症状并询问用药建议。",
            [
                T(
                    "Good morning. I'm Dr. Green. What brings you in today?",
                    "早上好，我是 Green 医生。今天哪里不舒服？",
                    [
                        K("描述症状", "I have a fever / a sore throat",
                            "i have a fever", "fever", "i have a sore throat", "sore throat",
                            "i have a headache", "headache", "i have a cough", "cough",
                            "stomachache", "runny nose", "sick", "don't feel well", "not feeling well"),
                        K("说明持续时间", "for two days / since yesterday",
                            "for two days", "for three days", "since yesterday", "since monday",
                            "for a week", "since last night", "for a few days"),
                        K("补充严重程度", "It hurts a lot",
                            "it hurts", "really bad", "a little", "terrible", "can't sleep",
                            "hard to breathe", "severe"),
                    ],
                    ["I don't feel well. I have a sore throat and a headache for two days. It hurts a lot when I swallow."],
                    "用 I have a... 说症状，说清持续多久（for two days / since yesterday），再补充感受。",
                    15),
                T(
                    "I see. Do you have a fever or a cough? And are you taking any medicine right now?",
                    "明白了。你发烧或咳嗽吗？目前有在吃什么药吗？",
                    [
                        K("回答发烧或咳嗽", "I don't have a fever / I have a cough",
                            "no fever", "i don't have a fever", "i have a cough", "no cough",
                            "a little fever", "yes i have", "no i don't"),
                        K("说明用药情况", "I'm not taking any medicine",
                            "i'm taking", "i am taking", "medicine", "medication", "painkillers",
                            "no medicine", "nothing", "i'm not taking", "i took"),
                        K("补充过敏情况", "I'm not allergic to anything",
                            "allergic", "allergy", "no allergies", "allergic to", "penicillin"),
                    ],
                    ["I don't have a fever, but I have a cough. I'm not taking any medicine right now. I'm not allergic to anything."],
                    "先直接回答发烧/咳嗽，再说是否在用药；可以主动补充过敏情况。",
                    19),
                T(
                    "Thanks. It sounds like a common cold. You should rest and drink warm water. I'll give you some medicine. If it doesn't get better in three days, please come back. Any questions?",
                    "谢谢。听上去像是普通感冒。你应该多休息、喝温水。我给你开一些药。如果三天内没有好转，请再来复诊。有什么问题吗？",
                    [
                        K("询问服药方法", "How often should I take it?",
                            "how often", "how many times", "how much", "dosage", "how should i take",
                            "before meals", "after meals", "with food", "side effects"),
                        K("确认复诊安排", "come back in three days",
                            "three days", "come back", "come again", "get better", "follow up",
                            "if it doesn't get better"),
                        K("表达感谢", "Thank you, doctor",
                            "thank you", "thanks", "thanks a lot", "doctor", "appreciate"),
                    ],
                    ["Thank you, doctor. How often should I take the medicine, and should I take it after meals? If it doesn't get better in three days, I'll come back."],
                    "问清 How often / before or after meals，再确认 three days 后复诊，最后道谢。",
                    24),
            ]),
    ];
}
