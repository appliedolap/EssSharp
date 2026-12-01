/* ============================================================ */
/*   The SampleBasic database with the transactions behind two  */
/*   cells of Sample.Basic only: 100-10 in Jan, in New York and */
/*   in California (every measure and scenario). Actual Sales   */
/*   is 678 in each, in two transactions.                       */
/*                                                              */
/*   It is create.samplebasic.database.sqlserver.sql, the whole */
/*   database, with every other SALES row and the LEDGER and    */
/*   IMAGES rows left out, so a drill-through on those cells    */
/*   returns the same rows from either. Make it again from the  */
/*   whole script when that changes.                            */
/* ============================================================ */
drop database if exists SampleBasic;
go

create database SampleBasic;
go

USE SampleBasic;

/* ============================================================ */
/*   Create a user for the database                             */
/* ============================================================ */
--drop user if exists samplebasic;
--drop login samplebasic;
--create login samplebasic with password = '$(DATABASE_ADMIN_PASSWORD)';
--create user samplebasic for login [samplebasic];
--alter role [db_owner] add member [samplebasic];

/* ============================================================ */
/*   Drop constraints                                       */
/* ============================================================ */
alter table PRODUCT
    drop constraint FK_PRODUCT_REF_FAMILY 
go

alter table MARKET
    drop constraint FK_MARKET_REF_POPULATI 
go

alter table MARKET
    drop constraint FK_MARKET_REF_REGION 
go

alter table SALES
    drop constraint FK_SALESFACT_REF_MARKET 
go

alter table SALES
    drop constraint FK_SALESFACT_REF_MEASURES 
go

alter table SALES
    drop constraint FK_SALESFACT_REF_PRODUCT 
go

alter table SALES
    drop constraint FK_SALESFACT_REF_SCENARIO 
go

alter table SALES
    drop constraint FK_SALESFACT_REF_SUPPLIER
go


/* ============================================================ */
/*   Drop tables                                       */
/* ============================================================ */
drop table PRODUCTDIM;
go

drop table FAMILY;
go

drop table MEASURES;
go

drop table POPULATION;
go

drop table REGION;
go

drop table SCENARIO;
go

drop table SUPPLIER;
go

drop table PRODUCT;
go

drop table MARKET;
go

drop table SALES;
go

drop table YEARDIM;
go

drop table LEDGER;
go

drop table IMAGES;
go




/* ============================================================ */
/*   Table: PRODUCTDIM                                          */
/* ============================================================ */
create table PRODUCTDIM
(
    FAMILY             varchar(15)           not null,
    FAMILY_ALIAS       varchar(25)           null    ,
    CONSOLIDATION      varchar(1)            null    ,
    SKU                varchar(15)           not null,
    SKU_ALIAS          varchar(25)           null    ,
    constraint PK_PRODUCTDIM primary key (FAMILY, SKU)
)
go

/* ============================================================ */
/*   Index: IX_PRODUCTDIM_SKU                                   */
/* ============================================================ */
create index IX_PRODUCTDIM_SKU on PRODUCTDIM (SKU)
go

/* ============================================================ */
/*   Table: FAMILY                                              */
/* ============================================================ */
create table FAMILY
(
    FAMILYID           int                   not null,
    FAMILY             varchar(15)           null    ,
    FAMILY_ALIAS       varchar(25)           null    ,
    INTRODATE          datetime              null    ,
    constraint PK_FAMILY primary key (FAMILYID)
)
go

/* ============================================================ */
/*   Table: MEASURES                                            */
/* ============================================================ */
create table MEASURES
(
    SORTKEY            int                   not null,
    MEASURESID         int                   not null,
    PARENT             varchar(85)           null    ,
    CHILD              varchar(85)           not null,
    MEASURES_ALIAS     varchar(85)           null    ,
    CONSOLIDATION      varchar(85)           null    ,
    TWOPASSCALC        varchar(85)           null    ,
    STORAGE            varchar(85)           null    ,
    VARIANCEREPORTING  varchar(85)           null    ,
    TIMEBALANCE        varchar(85)           null    ,
    SKIP               varchar(85)           null    ,
    UDA                varchar(85)           null    ,
    FORMULA            varchar(255)          null    ,
    COMMENT_ESSBASE    varchar(85)           null    ,
    constraint PK_MEASURES primary key (MEASURESID)
)
go

/* ============================================================ */
/*   Table: POPULATION                                          */
/* ============================================================ */
create table POPULATION
(
    POPULATIONID       int                   not null,
    POPGROUP           varchar(15)           null    ,
    POPULATION         int                   null    ,
    POPULATION_ALIAS   varchar(25)           null    ,
    constraint PK_POPULATION primary key (POPULATIONID)
)
go

/* ============================================================ */
/*   Table: REGION                                              */
/* ============================================================ */
create table REGION
(
    REGIONID           int                   not null,
    REGION             varchar(15)           null    ,
    UDA                varchar(85)           null    ,
    DIRECTOR           varchar(50)           null    ,
    constraint PK_REGION primary key (REGIONID)
)
go

/* ============================================================ */
/*   Table: SCENARIO                                            */
/* ============================================================ */
create table SCENARIO
(
    SCENARIOID         int                   not null,
    SCENARIO           varchar(15)           null    ,
    CONSOLIDATION      varchar(1)            null    ,
    constraint PK_SCENARIO primary key (SCENARIOID)
)
go

/* ============================================================ */
/*   Table: SUPPLIER                                            */
/* ============================================================ */
create table SUPPLIER
(
    SUPPLIERID         int                   not null,
    SUPPLIER_ALIAS     varchar(50)           null    ,
    ADDRESS            varchar(25)           null    ,
    CITY               varchar(25)           null    ,
    STATE              varchar(25)           null    ,
    ZIP                varchar(20)           null    ,
    COUNTRY            varchar(25)           null    ,
    constraint PK_SUPPLIER primary key (SUPPLIERID)
)
go

/* ============================================================ */
/*   Table: PRODUCT                                             */
/* ============================================================ */
create table PRODUCT
(
    PRODUCTID          int                   not null,
    FAMILYID           int                   null    ,
    SKU                varchar(15)           null    ,
    SKU_ALIAS          varchar(25)           null    ,
    CAFFEINATED        varchar(5)            null    ,
    OUNCES             int                   null    ,
    PKGTYPE            varchar(15)           null    ,
    INTRODATE          datetime              null    ,
    constraint PK_PRODUCT primary key (PRODUCTID)
)
go

/* ============================================================ */
/*   Index: IX_SKU                                              */
/* ============================================================ */
create index IX_SKU on PRODUCT (SKU)
go

/* ============================================================ */
/*   Table: MARKET                                              */
/* ============================================================ */
create table MARKET
(
    STATEID            int                   not null,
    REGIONID           int                   null    ,
    STATE              varchar(25)           null    ,
    UDAMKTSIZE         varchar(85)           null    ,
    UDAMKTTYPE         varchar(85)           null    ,
    POPULATIONID       int                   null    ,
    constraint PK_MARKET primary key (STATEID)
)
go

/* ============================================================ */
/*   Table: SALES                                               */
/* ============================================================ */
create table SALES
(
    STATEID            int                   null    ,
    PRODUCTID          int                   null    ,
    SCENARIOID         int                   null    ,
    MEASURESID         int                   null    ,
    SUPPLIERID         int                   null    ,
    TRANSDATE          datetime              null    ,
    AMOUNT             float(53)             null    ,
    SALESID            int identity(1, 1)    not null,
    constraint PK_SALES primary key (SALESID)
)
go

/* ============================================================ */
/*   Index: IX_STATEID                                          */
/* ============================================================ */
create index IX_STATEID on SALES (STATEID)
go

/* ============================================================ */
/*   Index: IX_PRODUCTID                                        */
/* ============================================================ */
create index IX_PRODUCTID on SALES (PRODUCTID)
go

/* ============================================================ */
/*   Index: IX_SCENARIOID                                       */
/* ============================================================ */
create index IX_SCENARIOID on SALES (SCENARIOID)
go

/* ============================================================ */
/*   Index: IX_MEASUREID                                        */
/* ============================================================ */
create index IX_MEASUREID on SALES (MEASURESID)
go

/* ============================================================ */
/*   Index: IX_SUPPLIERID                                       */
/* ============================================================ */
create index IX_SUPPLIERID on SALES (SUPPLIERID)
go

/* ============================================================ */
/*   Index: IX_TRANSDATE                                        */
/* ============================================================ */
create index IX_TRANSDATE on SALES (TRANSDATE)
go

/* ============================================================ */
/*   Table: YEARDIM                                                */
/* ============================================================ */
create table YEARDIM
(
    MONTH              varchar(50)           not null,
    MONTHNUM           int                   not null,
    QUARTER            varchar(50)           not null,
    QUARTERNUM         int                   not null,
    constraint PK_YEARDIM primary key (MONTHNUM),
    constraint UQ_YEARDIM_MONTH unique (MONTH)
)
go

/* ============================================================ */
/*   Table: LEDGER                                        */
/* ============================================================ */
create table LEDGER
(
	STATEID            int                   not null,
	PRODUCTID          int                   not null,
	MEASURESID         int                   not null,
	TRANSDATE          datetime              not null,
	ENTRYID            nvarchar(50)          not null,
	DESCRIPTION        nvarchar(255)         null,
	DR                 float                 null,
	CR                 float                 null,
	DOCUMENTID         bigint                null,
    constraint PK_LEDGER primary key   
    (
	    STATEID asc,
	    PRODUCTID asc,
	    MEASURESID asc,
	    TRANSDATE asc,
	    ENTRYID asc
    )
) 
go

/* ============================================================ */
/*   Index: IX_LEDGER_STATEID                                          */
/* ============================================================ */
create index IX_LEDGER_STATEID on LEDGER (STATEID)
go

/* ============================================================ */
/*   Index: IX_LEDGER_PRODUCTID                                        */
/* ============================================================ */
create index IX_LEDGER_PRODUCTID on LEDGER (PRODUCTID)
go

/* ============================================================ */
/*   Index: IX_LEDGER_MEASUREID                                        */
/* ============================================================ */
create index IX_LEDGER_MEASUREID on LEDGER (MEASURESID)
go

/* ============================================================ */
/*   Index: IX_LEDGER_TRANSDATE                                        */
/* ============================================================ */
create index IX_LEDGER_TRANSDATE on LEDGER (TRANSDATE)
go

/* ============================================================ */
/*   Index: IX_LEDGER_DOCUMENTID                                        */
/* ============================================================ */
create index IX_LEDGER_DOCUMENTID on LEDGER (DOCUMENTID)
go

/* ============================================================ */
/*   Table: IMAGES                                        */
/* ============================================================ */
create table IMAGES (
	DOCUMENTID         bigint                not null,
	IMAGE              varbinary(max)        not null,
 constraint PK_IMAGES primary key (DOCUMENTID asc)
)
go

alter table PRODUCT
    add constraint FK_PRODUCT_REF_FAMILY foreign key  (FAMILYID)
       references FAMILY (FAMILYID)
go

alter table MARKET
    add constraint FK_MARKET_REF_POPULATI foreign key  (POPULATIONID)
       references POPULATION (POPULATIONID)
go

alter table MARKET
    add constraint FK_MARKET_REF_REGION foreign key  (REGIONID)
       references REGION (REGIONID)
go

alter table SALES
    add constraint FK_SALESFACT_REF_MARKET foreign key  (STATEID)
       references MARKET (STATEID)
go

alter table SALES
    add constraint FK_SALESFACT_REF_MEASURES foreign key  (MEASURESID)
       references MEASURES (MEASURESID)
go

alter table SALES
    add constraint FK_SALESFACT_REF_PRODUCT foreign key  (PRODUCTID)
       references PRODUCT (PRODUCTID)
go

alter table SALES
    add constraint FK_SALESFACT_REF_SCENARIO foreign key  (SCENARIOID)
       references SCENARIO (SCENARIOID)
go

alter table SALES
    add constraint FK_SALESFACT_REF_SUPPLIER foreign key  (SUPPLIERID)
       references SUPPLIER (SUPPLIERID)
go

alter table LEDGER
    add constraint FK_LEDGER_REF_MARKET foreign key  (STATEID)
       references MARKET (STATEID)
go

alter table LEDGER
    add constraint FK_LEDGER_REF_PRODUCT foreign key  (PRODUCTID)
       references PRODUCT (PRODUCTID)
go

alter table LEDGER
    add constraint FK_LEDGER_REF_MEASURES foreign key  (MEASURESID)
       references MEASURES (MEASURESID)
go

/* ============================================================ */
/*   Descriptions (MS_Description)                              */
/* ============================================================ */
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Parent/child source for the Product dimension of the Sample.Basic Essbase outline. One row per family and SKU pair, including the shared SKUs under the Diet alternate rollup.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'PRODUCTDIM';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Parent member name: a product family code such as 100, or Diet for the alternate rollup of diet drinks.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'PRODUCTDIM', @level2type = N'COLUMN', @level2name = N'FAMILY';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Alias of the parent member, such as Colas or Diet Drinks.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'PRODUCTDIM', @level2type = N'COLUMN', @level2name = N'FAMILY_ALIAS';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Consolidation operator of the SKU under its parent: + adds to the parent, ~ is ignored. The shared SKUs under Diet use ~.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'PRODUCTDIM', @level2type = N'COLUMN', @level2name = N'CONSOLIDATION';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Child member name: the product SKU, such as 100-10.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'PRODUCTDIM', @level2type = N'COLUMN', @level2name = N'SKU';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Alias of the SKU, such as Cola.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'PRODUCTDIM', @level2type = N'COLUMN', @level2name = N'SKU_ALIAS';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Product families, the level 1 members of the Product dimension.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'FAMILY';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Key of the product family, referenced by PRODUCT.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'FAMILY', @level2type = N'COLUMN', @level2name = N'FAMILYID';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Essbase member name of the family, such as 100.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'FAMILY', @level2type = N'COLUMN', @level2name = N'FAMILY';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Alias of the family, such as Colas.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'FAMILY', @level2type = N'COLUMN', @level2name = N'FAMILY_ALIAS';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Date the family was introduced.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'FAMILY', @level2type = N'COLUMN', @level2name = N'INTRODATE';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Accounts of the Measures dimension of Sample.Basic, in outline order, with the member properties used to build the dimension.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'MEASURES';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Position of the member in the outline.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'MEASURES', @level2type = N'COLUMN', @level2name = N'SORTKEY';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Key of the measure, referenced by SALES and LEDGER.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'MEASURES', @level2type = N'COLUMN', @level2name = N'MEASURESID';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Parent member name.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'MEASURES', @level2type = N'COLUMN', @level2name = N'PARENT';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Member name, such as Sales or COGS.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'MEASURES', @level2type = N'COLUMN', @level2name = N'CHILD';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Alias of the member, such as Cost of Goods Sold for COGS.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'MEASURES', @level2type = N'COLUMN', @level2name = N'MEASURES_ALIAS';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Consolidation operator: + adds to the parent, - subtracts from it, ~ is ignored.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'MEASURES', @level2type = N'COLUMN', @level2name = N'CONSOLIDATION';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'T when the member is calculated in a second pass.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'MEASURES', @level2type = N'COLUMN', @level2name = N'TWOPASSCALC';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Data storage: X is dynamic calc, O is label only, empty is stored.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'MEASURES', @level2type = N'COLUMN', @level2name = N'STORAGE';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'E when the member is an expense for variance reporting.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'MEASURES', @level2type = N'COLUMN', @level2name = N'VARIANCEREPORTING';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Time balance: F takes the first period, L the last, empty sums the periods.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'MEASURES', @level2type = N'COLUMN', @level2name = N'TIMEBALANCE';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Time balance skip setting for missing or zero values.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'MEASURES', @level2type = N'COLUMN', @level2name = N'SKIP';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'User-defined attribute of the member.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'MEASURES', @level2type = N'COLUMN', @level2name = N'UDA';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Member formula, in Essbase calculation syntax.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'MEASURES', @level2type = N'COLUMN', @level2name = N'FORMULA';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Member comment.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'MEASURES', @level2type = N'COLUMN', @level2name = N'COMMENT_ESSBASE';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Population ranges, the members of the Population attribute dimension, assigned to states in MARKET.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'POPULATION';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Key of the range, referenced by MARKET.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'POPULATION', @level2type = N'COLUMN', @level2name = N'POPULATIONID';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Parent group of the range: Small, Medium, or Large.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'POPULATION', @level2type = N'COLUMN', @level2name = N'POPGROUP';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Upper bound of the range, in people.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'POPULATION', @level2type = N'COLUMN', @level2name = N'POPULATION';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Alias that spells out the range, such as 3,000,001--6,000,000.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'POPULATION', @level2type = N'COLUMN', @level2name = N'POPULATION_ALIAS';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Sales regions, the level 1 members of the Market dimension.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'REGION';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Key of the region, referenced by MARKET.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'REGION', @level2type = N'COLUMN', @level2name = N'REGIONID';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Member name: East, West, South, or Central.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'REGION', @level2type = N'COLUMN', @level2name = N'REGION';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'User-defined attribute of the region, such as Major Market.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'REGION', @level2type = N'COLUMN', @level2name = N'UDA';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Director responsible for the region.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'REGION', @level2type = N'COLUMN', @level2name = N'DIRECTOR';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Scenarios of Sample.Basic: Actual and Budget.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'SCENARIO';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Key of the scenario, referenced by SALES.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'SCENARIO', @level2type = N'COLUMN', @level2name = N'SCENARIOID';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Member name: Actual or Budget.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'SCENARIO', @level2type = N'COLUMN', @level2name = N'SCENARIO';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Consolidation operator: Actual adds to the parent, Budget (~) is ignored.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'SCENARIO', @level2type = N'COLUMN', @level2name = N'CONSOLIDATION';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Suppliers of the products sold. SALES records the supplier of each transaction. Suppliers are not an outline dimension; the drill-through report shows them.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'SUPPLIER';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Key of the supplier, referenced by SALES.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'SUPPLIER', @level2type = N'COLUMN', @level2name = N'SUPPLIERID';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Supplier name.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'SUPPLIER', @level2type = N'COLUMN', @level2name = N'SUPPLIER_ALIAS';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Street address.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'SUPPLIER', @level2type = N'COLUMN', @level2name = N'ADDRESS';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'City.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'SUPPLIER', @level2type = N'COLUMN', @level2name = N'CITY';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'State or province.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'SUPPLIER', @level2type = N'COLUMN', @level2name = N'STATE';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Postal code.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'SUPPLIER', @level2type = N'COLUMN', @level2name = N'ZIP';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Country.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'SUPPLIER', @level2type = N'COLUMN', @level2name = N'COUNTRY';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Products, the SKUs at level 0 of the Product dimension, with the values of the Caffeinated, Ounces, Pkg Type, and Intro Date attribute dimensions.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'PRODUCT';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Key of the product, referenced by SALES and LEDGER.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'PRODUCT', @level2type = N'COLUMN', @level2name = N'PRODUCTID';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Product family the SKU belongs to.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'PRODUCT', @level2type = N'COLUMN', @level2name = N'FAMILYID';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Essbase member name of the SKU, such as 100-10.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'PRODUCT', @level2type = N'COLUMN', @level2name = N'SKU';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Alias of the SKU, such as Cola.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'PRODUCT', @level2type = N'COLUMN', @level2name = N'SKU_ALIAS';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Caffeinated attribute: TRUE or FALSE.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'PRODUCT', @level2type = N'COLUMN', @level2name = N'CAFFEINATED';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Ounces attribute: container size in fluid ounces.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'PRODUCT', @level2type = N'COLUMN', @level2name = N'OUNCES';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Pkg Type attribute: Can or Bottle.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'PRODUCT', @level2type = N'COLUMN', @level2name = N'PKGTYPE';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Intro Date attribute: date the product was introduced.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'PRODUCT', @level2type = N'COLUMN', @level2name = N'INTRODATE';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'States, the level 0 members of the Market dimension.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'MARKET';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Key of the state, referenced by SALES and LEDGER.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'MARKET', @level2type = N'COLUMN', @level2name = N'STATEID';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Region the state belongs to.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'MARKET', @level2type = N'COLUMN', @level2name = N'REGIONID';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Member name of the state, such as New York.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'MARKET', @level2type = N'COLUMN', @level2name = N'STATE';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Market size user-defined attribute: Major Market or Small Market.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'MARKET', @level2type = N'COLUMN', @level2name = N'UDAMKTSIZE';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Market type user-defined attribute: New Market, or empty.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'MARKET', @level2type = N'COLUMN', @level2name = N'UDAMKTTYPE';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Population attribute of the state.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'MARKET', @level2type = N'COLUMN', @level2name = N'POPULATIONID';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Transactions behind Sample.Basic: one row per transaction, by state, product, scenario, measure, supplier, and date. The cube holds their monthly totals, and the drill-through report lists the Actual Sales rows. Several rows can share every dimension and date.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'SALES';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'State of the transaction.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'SALES', @level2type = N'COLUMN', @level2name = N'STATEID';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Product of the transaction.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'SALES', @level2type = N'COLUMN', @level2name = N'PRODUCTID';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Scenario of the transaction: Actual or Budget.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'SALES', @level2type = N'COLUMN', @level2name = N'SCENARIOID';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Measure the amount is recorded against, such as Sales, COGS, or Marketing.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'SALES', @level2type = N'COLUMN', @level2name = N'MEASURESID';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Supplier of the product.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'SALES', @level2type = N'COLUMN', @level2name = N'SUPPLIERID';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Date of the transaction. Its month is the Year dimension member.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'SALES', @level2type = N'COLUMN', @level2name = N'TRANSDATE';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Amount of the transaction for the measure.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'SALES', @level2type = N'COLUMN', @level2name = N'AMOUNT';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Key of the transaction. The other columns do not identify a row, since transactions repeat.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'SALES', @level2type = N'COLUMN', @level2name = N'SALESID';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Months and quarters of the Year dimension. It covers a single year: Sample.Basic does not distinguish years.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YEARDIM';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Member name of the month, such as Jan.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YEARDIM', @level2type = N'COLUMN', @level2name = N'MONTH';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Number of the month, 1 through 12.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YEARDIM', @level2type = N'COLUMN', @level2name = N'MONTHNUM';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Member name of the quarter the month rolls up to, such as Qtr1.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YEARDIM', @level2type = N'COLUMN', @level2name = N'QUARTER';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Number of the quarter, 1 through 4.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'YEARDIM', @level2type = N'COLUMN', @level2name = N'QUARTERNUM';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'General ledger lines behind the Marketing measure of Sample.Basic, by state, product, and date.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'LEDGER';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'State the entry is charged to.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'LEDGER', @level2type = N'COLUMN', @level2name = N'STATEID';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Product the entry is charged to.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'LEDGER', @level2type = N'COLUMN', @level2name = N'PRODUCTID';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Measure the entry is posted to. Every row is Marketing.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'LEDGER', @level2type = N'COLUMN', @level2name = N'MEASURESID';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Posting date of the entry.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'LEDGER', @level2type = N'COLUMN', @level2name = N'TRANSDATE';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Entry number: a number for Accounts Payable and Credit Memo entries, JV- and a number for General Journal entries.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'LEDGER', @level2type = N'COLUMN', @level2name = N'ENTRYID';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Source of the entry: Accounts Payable, Credit Memo, or General Journal.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'LEDGER', @level2type = N'COLUMN', @level2name = N'DESCRIPTION';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Debit amount. Set on Accounts Payable and General Journal entries.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'LEDGER', @level2type = N'COLUMN', @level2name = N'DR';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Credit amount, stored as a negative number. Set on Credit Memo entries. The amount of an entry is DR + CR.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'LEDGER', @level2type = N'COLUMN', @level2name = N'CR';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Scanned source document of the entry, when it has one. Most referenced documents are not in IMAGES.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'LEDGER', @level2type = N'COLUMN', @level2name = N'DOCUMENTID';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Scanned source documents of ledger entries, as PDF files.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'IMAGES';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Key of the document, referenced by LEDGER.DOCUMENTID.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'IMAGES', @level2type = N'COLUMN', @level2name = N'DOCUMENTID';
EXEC sys.sp_addextendedproperty @name = N'MS_Description', @value = N'Contents of the PDF file.', @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'IMAGES', @level2type = N'COLUMN', @level2name = N'IMAGE';
go



INSERT INTO PRODUCTDIM VALUES ('100','Colas','+','100-10','Cola');
INSERT INTO PRODUCTDIM VALUES ('100','Colas','+','100-20','Diet Cola');
INSERT INTO PRODUCTDIM VALUES ('100','Colas','+','100-30','Caffeine Free Cola');
INSERT INTO PRODUCTDIM VALUES ('200','Root Beer','+','200-10','Old Fashioned');
INSERT INTO PRODUCTDIM VALUES ('200','Root Beer','+','200-20','Diet Root Beer');
INSERT INTO PRODUCTDIM VALUES ('200','Root Beer','+','200-30','Sasparilla');
INSERT INTO PRODUCTDIM VALUES ('200','Root Beer','+','200-40','Birch Beer');
INSERT INTO PRODUCTDIM VALUES ('300','Cream Soda','+','300-10','Dark Cream');
INSERT INTO PRODUCTDIM VALUES ('300','Cream Soda','+','300-20','Vanilla Cream');
INSERT INTO PRODUCTDIM VALUES ('300','Cream Soda','+','300-30','Diet Cream');
INSERT INTO PRODUCTDIM VALUES ('400','Fruit Soda','+','400-10','Grape');
INSERT INTO PRODUCTDIM VALUES ('400','Fruit Soda','+','400-20','Orange');
INSERT INTO PRODUCTDIM VALUES ('400','Fruit Soda','+','400-30','Strawberry');
INSERT INTO PRODUCTDIM VALUES ('Diet','Diet Drinks','~','100-20','Diet Cola');
INSERT INTO PRODUCTDIM VALUES ('Diet','Diet Drinks','~','200-20','Diet Root Beer');
INSERT INTO PRODUCTDIM VALUES ('Diet','Diet Drinks','~','300-30','Diet Cream');
INSERT INTO FAMILY VALUES (1,'100','Colas','03/25/1996');
INSERT INTO FAMILY VALUES (2,'200','Root Beer','09/27/1995');
INSERT INTO FAMILY VALUES (3,'300','Cream Soda','06/26/1996');
INSERT INTO FAMILY VALUES (4,'400','Fruit Soda','10/01/1996');
INSERT INTO PRODUCT VALUES (1,1,'100-10','Cola','TRUE',12,'Can','03/25/1996');
INSERT INTO PRODUCT VALUES (2,1,'100-20','Diet Cola','TRUE',12,'Can','04/01/1996');
INSERT INTO PRODUCT VALUES (3,1,'100-30','Caffeine Free Cola','FALSE',16,'Bottle','04/01/1996');
INSERT INTO PRODUCT VALUES (4,2,'200-10','Old Fashioned','TRUE',12,'Bottle','09/27/1995');
INSERT INTO PRODUCT VALUES (5,2,'200-20','Diet Root Beer','TRUE',16,'Bottle','07/26/1996');
INSERT INTO PRODUCT VALUES (6,2,'200-30','Sasparilla','FALSE',12,'Bottle','12/10/1996');
INSERT INTO PRODUCT VALUES (7,2,'200-40','Birch Beer','FALSE',16,'Bottle','12/10/1996');
INSERT INTO PRODUCT VALUES (8,3,'300-10','Dark Cream','TRUE',20,'Bottle','06/26/1996');
INSERT INTO PRODUCT VALUES (9,3,'300-20','Vanilla Cream','TRUE',20,'Bottle','06/26/1996');
INSERT INTO PRODUCT VALUES (10,3,'300-30','Diet Cream','TRUE',12,'Can','06/26/1996');
INSERT INTO PRODUCT VALUES (11,4,'400-10','Grape','FALSE',32,'Bottle','10/01/1996');
INSERT INTO PRODUCT VALUES (12,4,'400-20','Orange','FALSE',32,'Bottle','10/01/1996');
INSERT INTO PRODUCT VALUES (13,4,'400-30','Strawberry','FALSE',32,'Bottle','10/01/1996');
INSERT INTO POPULATION VALUES (1,'Small',3000000,'LT/= 3,000,000');
INSERT INTO POPULATION VALUES (2,'Small',6000000,'3,000,001--6,000,000');
INSERT INTO POPULATION VALUES (3,'Medium',9000000,'6,000,001--9,000,000');
INSERT INTO POPULATION VALUES (4,'Medium',12000000,'9,000,001--12,000,000');
INSERT INTO POPULATION VALUES (5,'Medium',15000000,'12,000,001--15,000,000');
INSERT INTO POPULATION VALUES (6,'Medium',18000000,'15,000,001--18,000,000');
INSERT INTO POPULATION VALUES (7,'Large',21000000,'18,000,001--21,000,000');
INSERT INTO POPULATION VALUES (8,'Large',24000000,'21,000,001--24,000,000');
INSERT INTO POPULATION VALUES (9,'Large',27000000,'24,000,001--27,000,000');
INSERT INTO POPULATION VALUES (10,'Large',30000000,'27,000,001--30,000,000');
INSERT INTO POPULATION VALUES (11,'Large',33000000,'30,000,001--33,000,000');
INSERT INTO REGION VALUES (1,'East','Major Market','John West');
INSERT INTO REGION VALUES (2,'West','','Michael Sun');
INSERT INTO REGION VALUES (3,'South','Small Major','Eric Leaf');
INSERT INTO REGION VALUES (4,'Central','Major Market','Cindy Traveller');
INSERT INTO MARKET VALUES (1,1,'New York','Major Market','',7);
INSERT INTO MARKET VALUES (2,1,'Massachusetts','Major Market','',3);
INSERT INTO MARKET VALUES (3,1,'Florida','Major Market','',5);
INSERT INTO MARKET VALUES (4,1,'Connecticut','Small Market','',2);
INSERT INTO MARKET VALUES (5,1,'New Hampshire','Small Market','',1);
INSERT INTO MARKET VALUES (6,2,'California','Major Market','',11);
INSERT INTO MARKET VALUES (7,2,'Oregon','Small Market','',2);
INSERT INTO MARKET VALUES (8,2,'Washington','Small Market','',2);
INSERT INTO MARKET VALUES (9,2,'Utah','Small Market','',1);
INSERT INTO MARKET VALUES (10,2,'Nevada','Small Market','New Market',1);
INSERT INTO MARKET VALUES (11,3,'Texas','Major Market','',7);
INSERT INTO MARKET VALUES (12,3,'Oklahoma','Small Market','',2);
INSERT INTO MARKET VALUES (13,3,'Louisiana','Small Market','New Market',1);
INSERT INTO MARKET VALUES (14,3,'New Mexico','Small Market','',1);
INSERT INTO MARKET VALUES (15,4,'Illinois','Major Market','',4);
INSERT INTO MARKET VALUES (16,4,'Ohio','Major Market','',4);
INSERT INTO MARKET VALUES (17,4,'Wisconsin','Small Market','',2);
INSERT INTO MARKET VALUES (18,4,'Missouri','Small Market','',2);
INSERT INTO MARKET VALUES (19,4,'Iowa','Small Market','',1);
INSERT INTO MARKET VALUES (20,4,'Colorado','Major Market','New Market',2);
INSERT INTO MEASURES VALUES (100,1,'Measures','Profit','','+','','X','','','','','','');
INSERT INTO MEASURES VALUES (200,2,'Profit','Margin','','+','','X','','','','','','');
INSERT INTO MEASURES VALUES (300,3,'Margin','Sales','','+','','','','','','','','');
INSERT INTO MEASURES VALUES (400,4,'Margin','COGS','Cost of Goods Sold','-','','','E','','','','','');
INSERT INTO MEASURES VALUES (500,5,'Profit','Total Expenses','','-','','X','E','','','','','');
INSERT INTO MEASURES VALUES (600,6,'Total Expenses','Marketing','','+','','','E','','','','','');
INSERT INTO MEASURES VALUES (700,7,'Total Expenses','Payroll','','+','','','E','','','','','');
INSERT INTO MEASURES VALUES (800,8,'Total Expenses','Misc','Miscellaneous','+','','','E','','','','','');
INSERT INTO MEASURES VALUES (900,9,'Measures','Inventory','','~','','O','','','','','','');
INSERT INTO MEASURES VALUES (1000,10,'Inventory','Opening Inventory','','+','','','E','F','','','IF(NOT @ISMBR(Jan)) "Opening Inventory"=@PRIOR("Ending Inventory");ENDIF;"Ending Inventory"="Opening Inventory"+Additions-Sales;','');
INSERT INTO MEASURES VALUES (1100,11,'Inventory','Additions','','~','','','E','','','','','');
INSERT INTO MEASURES VALUES (1200,12,'Inventory','Ending Inventory','','~','','','E','L','','','','');
INSERT INTO MEASURES VALUES (1300,13,'Measures','Ratios','','~','','O','','','','','','');
INSERT INTO MEASURES VALUES (1400,14,'Ratios','Margin %','','+','T','X','','','','','Margin % Sales;','');
INSERT INTO MEASURES VALUES (1500,15,'Ratios','Profit %','','~','T','X','','','','','Profit % Sales;','');
INSERT INTO MEASURES VALUES (1600,16,'Ratios','Profit per Ounce','','~','T','X','','','','','Profit/@ATTRIBUTEVAL(Ounces);','');
INSERT INTO SCENARIO VALUES (1,'Actual','+');
INSERT INTO SCENARIO VALUES (2,'Budget','~');
INSERT INTO SUPPLIER VALUES (1,'High Tech Drinks','1344 Crossman Ave','Sunnyvale','California','94675','USA');
INSERT INTO SUPPLIER VALUES (2,'East Coast Beverage','900 Long Ridge Rd','Stamford','Connecticut','92001','USA');
INSERT INTO SUPPLIER VALUES (3,'Cool Canadian','1250 Boul Rene Levesque','Montreal','New York','H3B-W4B','Canada');
INSERT INTO SALES VALUES (1,1,2,3,1,'01/05/2011',38.4);
INSERT INTO SALES VALUES (1,1,2,3,1,'01/07/2011',544);
INSERT INTO SALES VALUES (1,1,1,3,1,'01/09/2011',644.1);
INSERT INTO SALES VALUES (1,1,2,3,1,'01/14/2011',6.4);
INSERT INTO SALES VALUES (1,1,1,3,1,'01/15/2011',33.9);
INSERT INTO SALES VALUES (1,1,2,3,1,'01/16/2011',51.2);
INSERT INTO SALES VALUES (6,1,2,3,1,'01/07/2011',840);
INSERT INTO SALES VALUES (6,1,1,3,1,'01/09/2011',501.72);
INSERT INTO SALES VALUES (6,1,1,3,1,'01/23/2011',176.28);
INSERT INTO SALES VALUES (1,1,2,4,1,'01/05/2011',15.6);
INSERT INTO SALES VALUES (1,1,2,4,1,'01/07/2011',221);
INSERT INTO SALES VALUES (1,1,1,4,1,'01/09/2011',257.45);
INSERT INTO SALES VALUES (1,1,2,4,1,'01/14/2011',2.6);
INSERT INTO SALES VALUES (1,1,1,4,1,'01/15/2011',13.55);
INSERT INTO SALES VALUES (1,1,2,4,1,'01/16/2011',20.8);
INSERT INTO SALES VALUES (6,1,2,4,1,'01/07/2011',340);
INSERT INTO SALES VALUES (6,1,1,4,1,'01/09/2011',200.54);
INSERT INTO SALES VALUES (6,1,1,4,1,'01/23/2011',70.46);
INSERT INTO SALES VALUES (1,1,2,6,1,'01/05/2011',4.8);
INSERT INTO SALES VALUES (1,1,2,6,1,'01/07/2011',68);
INSERT INTO SALES VALUES (1,1,1,6,1,'01/09/2011',89.3);
INSERT INTO SALES VALUES (1,1,2,6,1,'01/14/2011',0.8);
INSERT INTO SALES VALUES (1,1,1,6,1,'01/15/2011',4.7);
INSERT INTO SALES VALUES (1,1,2,6,1,'01/16/2011',6.4);
INSERT INTO SALES VALUES (6,1,2,6,1,'01/07/2011',90);
INSERT INTO SALES VALUES (6,1,1,6,1,'01/09/2011',69.56);
INSERT INTO SALES VALUES (6,1,1,6,1,'01/23/2011',24.44);
INSERT INTO SALES VALUES (1,1,2,7,1,'01/05/2011',2.4);
INSERT INTO SALES VALUES (1,1,2,7,1,'01/07/2011',34);
INSERT INTO SALES VALUES (1,1,1,7,1,'01/09/2011',48.45);
INSERT INTO SALES VALUES (1,1,2,7,1,'01/14/2011',0.4);
INSERT INTO SALES VALUES (1,1,1,7,1,'01/15/2011',2.55);
INSERT INTO SALES VALUES (1,1,2,7,1,'01/16/2011',3.2);
INSERT INTO SALES VALUES (6,1,2,7,1,'01/07/2011',40);
INSERT INTO SALES VALUES (6,1,1,7,1,'01/09/2011',37.74);
INSERT INTO SALES VALUES (6,1,1,7,1,'01/23/2011',13.26);
INSERT INTO SALES VALUES (1,1,2,10,1,'01/05/2011',121.8);
INSERT INTO SALES VALUES (1,1,2,10,1,'01/07/2011',1725.5);
INSERT INTO SALES VALUES (1,1,1,10,1,'01/09/2011',1995.95);
INSERT INTO SALES VALUES (1,1,2,10,1,'01/14/2011',20.3);
INSERT INTO SALES VALUES (1,1,1,10,1,'01/15/2011',105.05);
INSERT INTO SALES VALUES (1,1,2,10,1,'01/16/2011',162.4);
INSERT INTO SALES VALUES (6,1,2,10,1,'01/07/2011',2520);
INSERT INTO SALES VALUES (6,1,1,10,1,'01/09/2011',1554.74);
INSERT INTO SALES VALUES (6,1,1,10,1,'01/23/2011',546.26);
INSERT INTO SALES VALUES (1,1,1,11,1,'01/09/2011',611.8);
INSERT INTO SALES VALUES (1,1,1,11,1,'01/15/2011',32.2);
INSERT INTO SALES VALUES (1,1,2,11,1,'01/05/2011',36);
INSERT INTO SALES VALUES (1,1,2,11,1,'01/07/2011',510);
INSERT INTO SALES VALUES (1,1,2,11,1,'01/14/2011',6);
INSERT INTO SALES VALUES (1,1,2,11,1,'01/16/2011',48);
INSERT INTO SALES VALUES (6,1,1,11,1,'01/09/2011',476.56);
INSERT INTO SALES VALUES (6,1,1,11,1,'01/23/2011',167.44);
INSERT INTO SALES VALUES (6,1,2,11,1,'01/07/2011',750);
go

INSERT INTO YEARDIM VALUES ('Jan', 1, 'Qtr1', 1);
INSERT INTO YEARDIM VALUES ('Feb', 2, 'Qtr1', 1);
INSERT INTO YEARDIM VALUES ('Mar', 3, 'Qtr1', 1);
INSERT INTO YEARDIM VALUES ('Apr', 4, 'Qtr2', 2);
INSERT INTO YEARDIM VALUES ('May', 5, 'Qtr2', 2);
INSERT INTO YEARDIM VALUES ('Jun', 6, 'Qtr2', 2);
INSERT INTO YEARDIM VALUES ('Jul', 7, 'Qtr3', 3);
INSERT INTO YEARDIM VALUES ('Aug', 8, 'Qtr3', 3);
INSERT INTO YEARDIM VALUES ('Sep', 9, 'Qtr3', 3);
INSERT INTO YEARDIM VALUES ('Oct', 10, 'Qtr4', 4);
INSERT INTO YEARDIM VALUES ('Nov', 11, 'Qtr4', 4);
INSERT INTO YEARDIM VALUES ('Dec', 12, 'Qtr4', 4);
go


/* ============================================================ */
/*   Update sales transactions to a given year as defined in    */
/*   in the @targetyear variable below                          */
/* ============================================================ */

/* ============================================================ */
/*   The data is dated 2011. Shift it to @targetyear. The       */
/*   variables must be declared in this batch, after the last   */
/*   go, or the updates fail.                                   */
/* ============================================================ */
DECLARE @targetyear int = 2025;
DECLARE @baseyear int = 2011;
DECLARE @increment int = @targetyear - @baseyear;

UPDATE SALES SET TRANSDATE = DATEADD(year, @increment, TRANSDATE);
UPDATE LEDGER SET TRANSDATE = DATEADD(year, @increment, TRANSDATE);

-- Name the year in the date descriptions, so they follow @targetyear.
DECLARE @sales_date nvarchar(4000) = CONCAT(N'Date of the transaction. Every row falls in ', @targetyear,
    N'. Sample.Basic has no year dimension: the month of this date is the Year dimension member.');
DECLARE @ledger_date nvarchar(4000) = CONCAT(N'Posting date of the entry. Every row falls in ', @targetyear,
    N', the same year as SALES.');
EXEC sys.sp_updateextendedproperty @name = N'MS_Description', @value = @sales_date,
    @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'SALES',
    @level2type = N'COLUMN', @level2name = N'TRANSDATE';
EXEC sys.sp_updateextendedproperty @name = N'MS_Description', @value = @ledger_date,
    @level0type = N'SCHEMA', @level0name = N'dbo', @level1type = N'TABLE', @level1name = N'LEDGER',
    @level2type = N'COLUMN', @level2name = N'TRANSDATE';
go

